using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using VigorCrm.Application.Admin; // si besoin de types existants
using VigorCrm.Application.Contacts;
using VigorCrm.Infrastructure.Persistence;
using VigorCrm.Domain.Entities;

namespace VigorCrm.Application.Employee;

public interface IEmployeeInteractionsService
{
    // Notifications
    Task<MyNotificationDto[]> GetMyNotificationsAsync(Guid me, bool unreadOnly);
    Task MarkNotificationReadAsync(Guid me, Guid notificationId);

    // Meetings / Groupes
    Task<MeetingGroupDto> CreateMeetingGroupAsync(Guid ownerId, CreateMeetingGroupRequest req);
    Task AddMemberAsync(Guid ownerId, Guid groupId, AddMemberToGroupRequest req);
    Task RemoveMemberAsync(Guid ownerId, Guid groupId, Guid userId);

    // Thread & Messages pour un groupe (type = meeting)
    Task<EnsureMeetingThreadResponse> EnsureMeetingThreadAsync(Guid groupId, Guid creatorId);
    Task<MessageDto> PostMessageAsync(Guid senderId, Guid interactionId, PostMessageRequest req, bool isAdmin = false);
    Task<MessageDto[]> ListMessagesAsync(Guid interactionId, int page, int pageSize);
    Task MarkMessageSeenAsync(Guid me, Guid messageId);
    Task<MessageViewerDto[]> ListMessageViewersAsync(Guid messageId);
    Task EndMeetingAsync(Guid userId, Guid interactionId);
    Task ResumeMeetingAsync(Guid userId, Guid interactionId);

    // Appels / Emails
    Task LogCallAsync(Guid me, LogCallRequest req);
    Task LogEmailAsync(Guid me, LogEmailRequest req);

    // Externe (chat)
    Task<Guid> StartExternalChatAsync(Guid me, StartExternalChatRequest req);
    Task<ChatMessageDto> SendChatMessageAsync(Guid me, SendChatMessageRequest req);
    Task<ChatMessageDto[]> ListChatMessagesAsync(Guid sessionId, int page, int pageSize);
}

public class EmployeeInteractionsService : IEmployeeInteractionsService
{
    private readonly CrmDbContext _db;
    public EmployeeInteractionsService(CrmDbContext db) { _db = db; }

    // --------------- Notifications ----------------
    public async Task<MyNotificationDto[]> GetMyNotificationsAsync(Guid me, bool unreadOnly)
    {
        var q = _db.Notifications.AsNoTracking().Where(n => n.RecipientId == me);
        if (unreadOnly) q = q.Where(n => !n.IsRead);
        var list = await q.OrderByDescending(n => n.CreatedAt).ToListAsync();
        return list.Select(n => new MyNotificationDto(n.Id, n.Title, n.Body, n.IsRead, n.CreatedAt)).ToArray();
    }

    public async Task MarkNotificationReadAsync(Guid me, Guid notificationId)
    {
        var n = await _db.Notifications.FirstOrDefaultAsync(x => x.Id == notificationId && x.RecipientId == me)
            ?? throw new KeyNotFoundException("Notification introuvable.");
        if (!n.IsRead) { n.IsRead = true; await _db.SaveChangesAsync(); }
    }

    // --------------- Meetings / Groupes ----------------
    public async Task<MeetingGroupDto> CreateMeetingGroupAsync(Guid ownerId, CreateMeetingGroupRequest req)
    {
        // Créer le group
        var g = new AppGroup
        {
            Name = req.Name,
            Description = req.Description,
            Visibility = req.Visibility,
            CreatedBy = ownerId,
            CreatedAt = DateTime.UtcNow
        };
        _db.AppGroups.Add(g);
        await _db.SaveChangesAsync(); // Save pour obtenir l'ID

        // Owner devient membre avec le rôle "owner" (qui est aussi admin)
        _db.GroupMembers.Add(new GroupMember
        {
            GroupId = g.Id,
            UserId = ownerId,
            RoleInGroup = "owner", // Le créateur est owner (admin)
            JoinedAt = DateTime.UtcNow
        });

        // Ajouter les utilisateurs sélectionnés
        var contactUserService = new ContactUserService(_db);
        var userIdsToAdd = new List<Guid>();

        if (req.UserIds != null && req.UserIds.Length > 0)
        {
            userIdsToAdd.AddRange(req.UserIds);
        }

        // Convertir les contacts en utilisateurs et les ajouter
        if (req.ContactIds != null && req.ContactIds.Length > 0)
        {
            foreach (var contactId in req.ContactIds)
            {
                try
                {
                    var user = await contactUserService.GetOrCreateUserForContactAsync(contactId, ownerId);
                    if (!userIdsToAdd.Contains(user.Id) && user.Id != ownerId)
                    {
                        userIdsToAdd.Add(user.Id);
                    }
                }
                catch
                {
                    // Ignorer les contacts invalides
                }
            }
        }

        // Ajouter tous les membres au groupe
        foreach (var userId in userIdsToAdd.Distinct())
        {
            if (userId != ownerId) // Owner est déjà ajouté
            {
                _db.GroupMembers.Add(new GroupMember
                {
                    GroupId = g.Id,
                    UserId = userId,
                    RoleInGroup = "member",
                    JoinedAt = DateTime.UtcNow
                });
            }
        }

        await _db.SaveChangesAsync();

        return new MeetingGroupDto(g.Id, g.Name, g.Description, g.Visibility, ownerId, g.CreatedAt);
    }

    public async Task AddMemberAsync(Guid ownerId, Guid groupId, AddMemberToGroupRequest req)
    {
        // Valider qu'on a soit UserId soit ContactId
        if (!req.UserId.HasValue && !req.ContactId.HasValue)
            throw new ArgumentException("Vous devez spécifier soit UserId soit ContactId.");
        
        if (req.UserId.HasValue && req.ContactId.HasValue)
            throw new ArgumentException("Vous ne pouvez pas spécifier à la fois UserId et ContactId.");

        // Vérifier que l'utilisateur qui ajoute est membre du groupe
        var gmOwner = await _db.GroupMembers.FirstOrDefaultAsync(m => m.GroupId == groupId && m.UserId == ownerId)
            ?? throw new UnauthorizedAccessException("Vous n'êtes pas membre du groupe.");

        // Pour les groupes de réunion (meeting), tous les membres peuvent ajouter d'autres membres
        // Vérifier si c'est un groupe de réunion en cherchant une interaction de type "meeting"
        var meetingType = await _db.InteractionTypes.FirstOrDefaultAsync(t => t.Code == "meeting");
        var isMeetingGroup = meetingType != null && await _db.Interactions
            .Include(i => i.TypeLinks)
            .AnyAsync(i => i.GroupId == groupId && i.TypeLinks.Any(l => l.InteractionTypeId == meetingType.Id));

        // Si c'est un groupe de réunion, tous les membres peuvent ajouter
        // Sinon, seuls owner/admin peuvent ajouter
        if (!isMeetingGroup && gmOwner.RoleInGroup != "owner" && gmOwner.RoleInGroup != "admin")
            throw new UnauthorizedAccessException("Seul le propriétaire/admin peut ajouter des membres.");

        Guid userId;
        AppUser userToAdd;

        if (req.UserId.HasValue)
        {
            // C'est un utilisateur existant
            userToAdd = await _db.AppUsers.FirstOrDefaultAsync(u => u.Id == req.UserId.Value)
                ?? throw new KeyNotFoundException("Utilisateur introuvable.");
            userId = userToAdd.Id;
        }
        else
        {
            // C'est un contact, on doit le convertir en utilisateur
            var contactUserService = new ContactUserService(_db);
            userToAdd = await contactUserService.GetOrCreateUserForContactAsync(req.ContactId!.Value, ownerId);
            userId = userToAdd.Id;
        }

        // Vérifier que l'utilisateur n'est pas déjà membre
        var exists = await _db.GroupMembers.AnyAsync(m => m.GroupId == groupId && m.UserId == userId);
        if (exists)
            throw new InvalidOperationException("L'utilisateur est déjà membre du groupe.");

        // Ajouter le membre
        _db.GroupMembers.Add(new GroupMember
        {
            GroupId = groupId,
            UserId = userId,
            RoleInGroup = "member",
            JoinedAt = DateTime.UtcNow
        });

        // Si c'est un groupe de réunion, ajouter automatiquement le nouveau membre comme participant
        // à toutes les interactions de type "meeting" de ce groupe
        if (isMeetingGroup && meetingType != null)
        {
            var meetingInteractions = await _db.Interactions
                .Include(i => i.TypeLinks)
                .Where(i => i.GroupId == groupId && i.TypeLinks.Any(l => l.InteractionTypeId == meetingType.Id))
                .ToListAsync();

            foreach (var interaction in meetingInteractions)
            {
                var alreadyParticipant = await _db.InteractionParticipants
                    .AnyAsync(p => p.InteractionId == interaction.Id && p.UserId == userId);
                
                if (!alreadyParticipant)
                {
                    _db.InteractionParticipants.Add(new InteractionParticipant
                    {
                        InteractionId = interaction.Id,
                        UserId = userId,
                        ParticipantRole = "attendee",
                        AddedAt = DateTime.UtcNow
                    });
                }
            }
        }

        await _db.SaveChangesAsync();
    }

    public async Task RemoveMemberAsync(Guid ownerId, Guid groupId, Guid userId)
    {
        var gmOwner = await _db.GroupMembers.FirstOrDefaultAsync(m => m.GroupId == groupId && m.UserId == ownerId)
            ?? throw new UnauthorizedAccessException("Vous n'êtes pas membre du groupe.");
        if (gmOwner.RoleInGroup != "owner" && gmOwner.RoleInGroup != "admin")
            throw new UnauthorizedAccessException("Seul le propriétaire/admin peut retirer des membres.");

        var gm = await _db.GroupMembers.FirstOrDefaultAsync(m => m.GroupId == groupId && m.UserId == userId)
            ?? throw new KeyNotFoundException("Membre introuvable.");
        _db.GroupMembers.Remove(gm);
        await _db.SaveChangesAsync();
    }

    // --------------- Thread meeting & Messages ----------------
    public async Task<EnsureMeetingThreadResponse> EnsureMeetingThreadAsync(Guid groupId, Guid creatorId)
    {
        // Vérifier que le créateur est membre du groupe
        var isMember = await _db.GroupMembers.AnyAsync(m => m.GroupId == groupId && m.UserId == creatorId);
        if (!isMember)
            throw new UnauthorizedAccessException("Vous n'êtes pas membre de ce groupe.");

        // Vérifie qu'un thread meeting existe pour ce groupe, sinon crée Interaction + type link
        var meetingType = await _db.InteractionTypes.FirstOrDefaultAsync(t => t.Code == "meeting");
        if (meetingType == null)
            throw new KeyNotFoundException("Type 'meeting' introuvable.");

        var thread = await _db.Interactions
            .Include(i => i.TypeLinks)
            .FirstOrDefaultAsync(i => i.GroupId == groupId && 
                                     i.TypeLinks.Any(l => l.InteractionTypeId == meetingType.Id));
        if (thread == null)
        {
            thread = new Interaction
            {
                GroupId = groupId,
                CreatedBy = creatorId,
                CreatedAt = DateTime.UtcNow,
                OccurredAt = DateTime.UtcNow,
                Content = "Meeting thread",
                Subject = "Réunion de groupe"
            };
            _db.Interactions.Add(thread);
            await _db.SaveChangesAsync(); // Save to get the Id
            
            _db.InteractionTypeLinks.Add(new InteractionTypeLink
            {
                InteractionId = thread.Id,
                InteractionTypeId = meetingType.Id
            });

            // Ajouter tous les membres du groupe comme participants
            var groupMembers = await _db.GroupMembers
                .Where(m => m.GroupId == groupId)
                .Select(m => m.UserId)
                .ToListAsync();

            foreach (var memberId in groupMembers)
            {
                var role = memberId == creatorId ? "organizer" : "attendee";
                _db.InteractionParticipants.Add(new InteractionParticipant
                {
                    InteractionId = thread.Id,
                    UserId = memberId,
                    ParticipantRole = role,
                    AddedAt = DateTime.UtcNow
                });
            }

            await _db.SaveChangesAsync();
        }
        return new EnsureMeetingThreadResponse(thread.Id);
    }

    public async Task<MessageDto> PostMessageAsync(Guid senderId, Guid interactionId, PostMessageRequest req, bool isAdmin = false)
    {
        // Récupérer l'interaction (sans inclure le groupe pour éviter les problèmes avec les colonnes ignorées)
        var it = await _db.Interactions
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == interactionId)
                 ?? throw new KeyNotFoundException("Interaction introuvable.");
        
        // Empêcher l'envoi de messages si la réunion est terminée
        if (it.WorkflowStatus == "ended" && !isAdmin)
            throw new InvalidOperationException("Cette réunion est terminée. Veuillez la reprendre pour envoyer de nouveaux messages.");

        // Vérifier si l'utilisateur peut participer (membre du groupe ou admin)
        if (it.GroupId.HasValue && !isAdmin)
        {
            var isMember = await _db.GroupMembers
                .AnyAsync(m => m.GroupId == it.GroupId.Value && m.UserId == senderId);
            if (!isMember)
                throw new UnauthorizedAccessException("Vous n'êtes pas membre de ce groupe.");
        }

        var msg = new Message
        {
            InteractionId = interactionId,
            AuthorId = senderId, // Utiliser AuthorId qui correspond à author_id dans la base
            SenderId = senderId, // Utiliser aussi SenderId pour garantir que le bon utilisateur est utilisé
            Subject = req.Subject,
            Body = req.Body,
            CreatedAt = DateTime.UtcNow,
            ReplyToMessageId = req.ReplyToMessageId
        };
        _db.Messages.Add(msg);

        // Créer des receipts pour tous les membres du groupe (sauf l'expéditeur)
        // Si admin, créer des receipts pour tous les membres
        if (it.GroupId != null)
        {
            var members = await _db.GroupMembers
                .Where(m => m.GroupId == it.GroupId.Value && m.UserId != senderId)
                .Select(m => m.UserId)
                .ToListAsync();

            foreach (var uid in members.Distinct())
            {
                _db.MessageReceipts.Add(new MessageReceipt
                {
                    MessageId = msg.Id,
                    RecipientId = uid,
                    DeliveredAt = DateTime.UtcNow
                });
            }
        }
        else
        {
            // Si pas de groupe, créer des receipts pour tous les participants de l'interaction (sauf l'expéditeur)
            var participants = await _db.InteractionParticipants
                .Where(p => p.InteractionId == interactionId && p.UserId != senderId)
                .Select(p => p.UserId)
                .ToListAsync();

            foreach (var uid in participants.Distinct())
            {
                _db.MessageReceipts.Add(new MessageReceipt
                {
                    MessageId = msg.Id,
                    RecipientId = uid,
                    DeliveredAt = DateTime.UtcNow
                });
            }
        }

        await _db.SaveChangesAsync();

        var totalRecipients = await _db.MessageReceipts.CountAsync(r => r.MessageId == msg.Id);
        var readCount = await _db.MessageReceipts.CountAsync(r => r.MessageId == msg.Id && r.SeenAt != null);
        
        // Récupérer les informations de l'expéditeur
        var sender = await _db.AppUsers
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Id == senderId);
        var senderIsAdmin = sender?.UserRoles.Any(ur => ur.Role.Name == "admin") ?? false;

        // Récupérer le message de réponse si présent
        string? replyToMessageBody = null;
        if (req.ReplyToMessageId.HasValue)
        {
            var replyToMsg = await _db.Messages
                .FirstOrDefaultAsync(m => m.Id == req.ReplyToMessageId.Value);
            replyToMessageBody = replyToMsg?.Body;
        }

        return new MessageDto(
            msg.Id, 
            senderId, // Utiliser directement senderId au lieu de msg.AuthorId ?? msg.SenderId
            sender?.FirstName,
            sender?.LastName,
            sender?.Email,
            msg.Subject, 
            msg.Body, 
            msg.CreatedAt, 
            readCount, 
            totalRecipients, 
            senderIsAdmin,
            req.ReplyToMessageId,
            replyToMessageBody
        );
    }

    public async Task<MessageDto[]> ListMessagesAsync(Guid interactionId, int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        // Récupérer les messages avec leurs relations Author et Sender
        var msgs = await _db.Messages
            .Where(m => m.InteractionId == interactionId)
            .Include(m => m.Author)
                .ThenInclude(s => s!.UserRoles)
                    .ThenInclude(ur => ur.Role)
            .Include(m => m.Sender)
                .ThenInclude(s => s!.UserRoles)
                    .ThenInclude(ur => ur.Role)
            .OrderBy(m => m.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var result = new List<MessageDto>();
        foreach (var m in msgs)
        {
            // Utiliser Sender si disponible, sinon Author
            // Priorité: SenderId > AuthorId (pour corriger les anciens messages)
            AppUser? sender = null;
            Guid senderId = Guid.Empty;
            
            // Toujours privilégier SenderId si disponible
            if (m.SenderId.HasValue)
            {
                // Si Sender est déjà chargé, l'utiliser
                if (m.Sender != null)
                {
                    sender = m.Sender;
                    senderId = m.SenderId.Value;
                }
                else
                {
                    // Sinon, charger explicitement l'utilisateur avec SenderId
                    sender = await _db.AppUsers
                        .Include(u => u.UserRoles)
                            .ThenInclude(ur => ur.Role)
                        .FirstOrDefaultAsync(u => u.Id == m.SenderId.Value);
                    senderId = m.SenderId.Value;
                }
            }
            // Si pas de SenderId, utiliser AuthorId
            else if (m.AuthorId.HasValue)
            {
                if (m.Author != null)
                {
                    sender = m.Author;
                    senderId = m.AuthorId.Value;
                }
                else
                {
                    sender = await _db.AppUsers
                        .Include(u => u.UserRoles)
                            .ThenInclude(ur => ur.Role)
                        .FirstOrDefaultAsync(u => u.Id == m.AuthorId.Value);
                    senderId = m.AuthorId.Value;
                }
            }
            
            var isAdmin = sender?.UserRoles.Any(ur => ur.Role.Name == "admin") ?? false;
            
            var readCount = await _db.MessageReceipts.CountAsync(r => r.MessageId == m.Id && r.SeenAt != null);
            var totalRecipients = await _db.MessageReceipts.CountAsync(r => r.MessageId == m.Id);
            
            // Récupérer le message de réponse si présent
            string? replyToMessageBody = null;
            if (m.ReplyToMessageId.HasValue)
            {
                var replyToMsg = await _db.Messages
                    .FirstOrDefaultAsync(msg => msg.Id == m.ReplyToMessageId.Value);
                replyToMessageBody = replyToMsg?.Body;
            }
            
            result.Add(new MessageDto(
                m.Id, 
                senderId,
                sender?.FirstName,
                sender?.LastName,
                sender?.Email,
                m.Subject, 
                m.Body, 
                m.CreatedAt, 
                readCount, 
                totalRecipients, 
                isAdmin,
                m.ReplyToMessageId,
                replyToMessageBody
            ));
        }

        return result.ToArray();
    }

    public async Task MarkMessageSeenAsync(Guid me, Guid messageId)
    {
        var r = await _db.MessageReceipts.FirstOrDefaultAsync(x => x.MessageId == messageId && x.RecipientId == me);
        if (r == null)
        {
            // Si pas de receipt (ex: ajout tardif au groupe), on crée directement un read
            _db.MessageReceipts.Add(new MessageReceipt
            {
                MessageId = messageId,
                RecipientId = me,
                DeliveredAt = DateTime.UtcNow,
                SeenAt = DateTime.UtcNow
            });
        }
        else
        {
            if (r.DeliveredAt == null) r.DeliveredAt = DateTime.UtcNow;
            r.SeenAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();
    }

    public async Task<MessageViewerDto[]> ListMessageViewersAsync(Guid messageId)
    {
        // Récupérer tous les viewers avec leurs informations complètes
        var viewers = await _db.MessageReceipts
            .Where(r => r.MessageId == messageId && r.SeenAt != null)
            .Include(r => r.Recipient)
            .OrderByDescending(x => x.SeenAt)
            .Select(r => new MessageViewerDto(
                r.RecipientId, 
                r.Recipient.Email, 
                r.Recipient.FirstName,
                r.Recipient.LastName,
                r.SeenAt!.Value))
            .ToArrayAsync();

        return viewers;
    }

    public async Task EndMeetingAsync(Guid userId, Guid interactionId)
    {
        // Vérifier que l'interaction existe
        var interaction = await _db.Interactions
            .Include(i => i.TypeLinks)
                .ThenInclude(tl => tl.InteractionType)
            .FirstOrDefaultAsync(i => i.Id == interactionId)
            ?? throw new KeyNotFoundException("Interaction introuvable.");

        // Vérifier que c'est une réunion
        var isMeeting = interaction.TypeLinks.Any(tl => tl.InteractionType.Code == "meeting");
        if (!isMeeting)
            throw new InvalidOperationException("Cette interaction n'est pas une réunion.");

        // Vérifier que l'utilisateur est l'organisateur
        var participant = await _db.InteractionParticipants
            .FirstOrDefaultAsync(p => p.InteractionId == interactionId && p.UserId == userId);
        
        if (participant == null || participant.ParticipantRole != "organizer")
            throw new UnauthorizedAccessException("Seul l'organisateur peut terminer la réunion.");

        // Si la réunion est déjà terminée, ne rien faire (idempotent)
        if (interaction.WorkflowStatus == "ended")
            return;

        // Marquer la réunion comme terminée
        interaction.WorkflowStatus = "ended";
        interaction.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task ResumeMeetingAsync(Guid userId, Guid interactionId)
    {
        // Vérifier que l'interaction existe
        var interaction = await _db.Interactions
            .Include(i => i.TypeLinks)
                .ThenInclude(tl => tl.InteractionType)
            .FirstOrDefaultAsync(i => i.Id == interactionId)
            ?? throw new KeyNotFoundException("Interaction introuvable.");

        // Vérifier que c'est une réunion
        var isMeeting = interaction.TypeLinks.Any(tl => tl.InteractionType.Code == "meeting");
        if (!isMeeting)
            throw new InvalidOperationException("Cette interaction n'est pas une réunion.");

        // Vérifier que l'utilisateur est l'organisateur
        var participant = await _db.InteractionParticipants
            .FirstOrDefaultAsync(p => p.InteractionId == interactionId && p.UserId == userId);
        
        if (participant == null || participant.ParticipantRole != "organizer")
            throw new UnauthorizedAccessException("Seul l'organisateur peut reprendre la réunion.");

        // Si la réunion n'est pas terminée, rien à faire
        if (interaction.WorkflowStatus != "ended")
            return;

        // Remettre la réunion en état actif
        interaction.WorkflowStatus = "pending";
        interaction.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
    }

    // --------------- Appels / Emails ----------------
    public async Task LogCallAsync(Guid me, LogCallRequest req)
    {
        // Valider qu'on a soit WithUserId soit WithContactId
        if (!req.WithUserId.HasValue && !req.WithContactId.HasValue)
            throw new ArgumentException("Vous devez spécifier soit WithUserId soit WithContactId.");

        if (req.WithUserId.HasValue && req.WithContactId.HasValue)
            throw new ArgumentException("Vous ne pouvez pas spécifier à la fois WithUserId et WithContactId.");

        Guid targetUserId;
        AppUser targetUser;

        if (req.WithUserId.HasValue)
        {
            // C'est un utilisateur existant
            targetUser = await _db.AppUsers.FirstOrDefaultAsync(u => u.Id == req.WithUserId.Value)
                ?? throw new KeyNotFoundException("Utilisateur introuvable.");
            targetUserId = targetUser.Id;
        }
        else
        {
            // C'est un contact, on doit le convertir en utilisateur
            var contactUserService = new ContactUserService(_db);
            targetUser = await contactUserService.GetOrCreateUserForContactAsync(req.WithContactId!.Value, me);
            targetUserId = targetUser.Id;
        }

        // Interaction de type "call"
        var callType = await _db.InteractionTypes.FirstOrDefaultAsync(t => t.Code == "call")
            ?? throw new KeyNotFoundException("Type 'call' introuvable.");
        
        var occurredAt = req.OccurredAt ?? DateTime.UtcNow;
        var it = new Interaction
        {
            CreatedBy = me,
            CreatedAt = DateTime.UtcNow,
            OccurredAt = occurredAt,
            Subject = req.Subject,
            Content = req.Notes ?? $"Appel avec {targetUser.FirstName} {targetUser.LastName}"
        };
        _db.Interactions.Add(it);
        await _db.SaveChangesAsync(); // Save to get the Id
        
        _db.InteractionTypeLinks.Add(new InteractionTypeLink 
        { 
            InteractionId = it.Id, 
            InteractionTypeId = callType.Id 
        });

        // Créer les participants : créateur (organizer) et l'autre utilisateur (attendee)
        _db.InteractionParticipants.Add(new InteractionParticipant
        {
            InteractionId = it.Id,
            UserId = me,
            ParticipantRole = "organizer",
            AddedAt = DateTime.UtcNow
        });
        _db.InteractionParticipants.Add(new InteractionParticipant
        {
            InteractionId = it.Id,
            UserId = targetUserId,
            ParticipantRole = "attendee",
            AddedAt = DateTime.UtcNow
        });

        // On log aussi côté Activity
        // Construire le metadata JSON correctement
        var metadata = new Dictionary<string, object>
        {
            { "entity", "Call" },
            { "entityId", it.Id.ToString() }
        };
        if (!string.IsNullOrEmpty(req.Notes))
        {
            metadata["notes"] = req.Notes;
        }
        var metadataJson = System.Text.Json.JsonSerializer.Serialize(metadata);
        
        _db.ActivityLogs.Add(new ActivityLog
        {
            UserId = me, 
            Action = "log", 
            OccurredAt = occurredAt,
            MetadataJson = metadataJson
        });

        await _db.SaveChangesAsync();
    }

    public async Task LogEmailAsync(Guid me, LogEmailRequest req)
    {
        // Valider qu'on a soit ToUserId soit ToContactId
        if (!req.ToUserId.HasValue && !req.ToContactId.HasValue)
            throw new ArgumentException("Vous devez spécifier soit ToUserId soit ToContactId.");

        if (req.ToUserId.HasValue && req.ToContactId.HasValue)
            throw new ArgumentException("Vous ne pouvez pas spécifier à la fois ToUserId et ToContactId.");

        Guid targetUserId;
        AppUser targetUser;

        if (req.ToUserId.HasValue)
        {
            // C'est un utilisateur existant
            targetUser = await _db.AppUsers.FirstOrDefaultAsync(u => u.Id == req.ToUserId.Value)
                ?? throw new KeyNotFoundException("Utilisateur destinataire introuvable.");
            targetUserId = targetUser.Id;
        }
        else
        {
            // C'est un contact, on doit le convertir en utilisateur
            var contactUserService = new ContactUserService(_db);
            targetUser = await contactUserService.GetOrCreateUserForContactAsync(req.ToContactId!.Value, me);
            targetUserId = targetUser.Id;
        }

        // Interaction de type "email"
        var emailType = await _db.InteractionTypes.FirstOrDefaultAsync(t => t.Code == "email")
            ?? throw new KeyNotFoundException("Type 'email' introuvable.");
        
        var occurredAt = req.OccurredAt ?? DateTime.UtcNow;
        var it = new Interaction
        {
            CreatedBy = me,
            CreatedAt = DateTime.UtcNow,
            OccurredAt = occurredAt,
            Subject = req.Subject,
            Content = $"Email envoyé à {targetUser.FirstName} {targetUser.LastName}"
        };
        _db.Interactions.Add(it);
        await _db.SaveChangesAsync(); // Save to get the Id
        
        _db.InteractionTypeLinks.Add(new InteractionTypeLink 
        { 
            InteractionId = it.Id, 
            InteractionTypeId = emailType.Id 
        });

        // Créer les participants : expéditeur (organizer) et destinataire (attendee)
        _db.InteractionParticipants.Add(new InteractionParticipant
        {
            InteractionId = it.Id,
            UserId = me,
            ParticipantRole = "organizer",
            AddedAt = DateTime.UtcNow
        });
        _db.InteractionParticipants.Add(new InteractionParticipant
        {
            InteractionId = it.Id,
            UserId = targetUserId,
            ParticipantRole = "attendee",
            AddedAt = DateTime.UtcNow
        });

        // Crée un message pour garder le contenu
        var msg = new Message
        {
            InteractionId = it.Id,
            AuthorId = me, // Utiliser AuthorId qui correspond à author_id dans la base
            SenderId = me, // Utiliser aussi SenderId pour garantir que le bon utilisateur est utilisé
            Subject = req.Subject,
            Body = req.Body,
            CreatedAt = occurredAt
        };
        _db.Messages.Add(msg);

        // Créer un receipt pour le destinataire
        _db.MessageReceipts.Add(new MessageReceipt
        {
            MessageId = msg.Id,
            RecipientId = targetUserId,
            DeliveredAt = occurredAt
        });

        await _db.SaveChangesAsync();
    }

    // --------------- Externe (chat) ----------------
    public async Task<Guid> StartExternalChatAsync(Guid me, StartExternalChatRequest req)
    {
        // ExternalUserId = AppUser avec rôle "external"
        var isExternal = await _db.UserRoles.AnyAsync(ur =>
            ur.UserId == req.ExternalUserId &&
            _db.AppRoles.Any(r => r.Id == ur.RoleId && r.Name == "external"));
        if (!isExternal) throw new InvalidOperationException("L'utilisateur cible n'est pas un 'external'.");

        var s = new ChatSession
        {
            CustomerId = req.ExternalUserId,
            CreatedAt = DateTime.UtcNow,
            IsClosed = false
        };
        _db.ChatSessions.Add(s);
        // log activité
        _db.ActivityLogs.Add(new ActivityLog { UserId = me, Entity = "ChatSession", EntityId = s.Id.ToString(), Action = "open", OccurredAt = DateTime.UtcNow });
        await _db.SaveChangesAsync();
        return s.Id;
    }

    public async Task<ChatMessageDto> SendChatMessageAsync(Guid me, SendChatMessageRequest req)
    {
        var s = await _db.ChatSessions.FirstOrDefaultAsync(x => x.Id == req.SessionId)
            ?? throw new KeyNotFoundException("Session introuvable.");
        if (s.IsClosed) throw new InvalidOperationException("Session fermée.");

        var m = new ChatMessage
        {
            SessionId = req.SessionId,
            SenderType = "agent",
            SenderId = me,
            Text = req.Text,
            CreatedAt = DateTime.UtcNow
        };
        _db.ChatMessages.Add(m);
        await _db.SaveChangesAsync();

        return new ChatMessageDto(m.Id, m.SessionId, m.SenderType, m.SenderId, m.Text, m.CreatedAt);
    }

    public async Task<ChatMessageDto[]> ListChatMessagesAsync(Guid sessionId, int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var items = await _db.ChatMessages
            .Where(x => x.SessionId == sessionId)
            .OrderBy(x => x.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return items.Select(m => new ChatMessageDto(m.Id, m.SessionId, m.SenderType, m.SenderId, m.Text, m.CreatedAt)).ToArray();
    }
}
