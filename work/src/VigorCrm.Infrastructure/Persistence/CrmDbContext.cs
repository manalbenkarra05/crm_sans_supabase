using Microsoft.EntityFrameworkCore;
using VigorCrm.Domain.Entities;
using VigorCrm.Infrastructure.Extensions;

namespace VigorCrm.Infrastructure.Persistence;

public class CrmDbContext : DbContext
{
    public CrmDbContext(DbContextOptions<CrmDbContext> options) : base(options) {}

    // Users & roles
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<AppRole> AppRoles => Set<AppRole>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();

    // Groups & members
    public DbSet<AppGroup> AppGroups => Set<AppGroup>();
    public DbSet<GroupMember> GroupMembers => Set<GroupMember>();

    // Interactions & types
    public DbSet<Interaction> Interactions => Set<Interaction>();
    public DbSet<InteractionType> InteractionTypes => Set<InteractionType>();
    public DbSet<InteractionTypeLink> InteractionTypeLinks => Set<InteractionTypeLink>();
    public DbSet<InteractionParticipant> InteractionParticipants => Set<InteractionParticipant>();

    // Messages & receipts
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<MessageReceipt> MessageReceipts => Set<MessageReceipt>();

    // Notes / Reminders / Activity / Objectives
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<Reminder> Reminders => Set<Reminder>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<Objective> Objectives => Set<Objective>();

    // Products & Deals (ventes)
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Deal> Deals => Set<Deal>();
    public DbSet<DealItem> DealItems => Set<DealItem>();

    // Externe / chatbot / feedback / tickets / commandes
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<CustomerFeedback> CustomerFeedbacks => Set<CustomerFeedback>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<ChatSession> ChatSessions => Set<ChatSession>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<ChatbotKnowledgeBase> ChatbotKnowledgeBase => Set<ChatbotKnowledgeBase>();
    public DbSet<SystemFeedback> SystemFeedbacks => Set<SystemFeedback>();

    // Notifications, modération, KPI, inventaire
    public DbSet<AppSettings> AppSettings => Set<AppSettings>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ModerationLog> ModerationLogs => Set<ModerationLog>();
    public DbSet<EmployeeKpiSnapshot> EmployeeKpiSnapshots => Set<EmployeeKpiSnapshot>();
    public DbSet<ProductInventoryTransaction> ProductInventoryTransactions => Set<ProductInventoryTransaction>();

    // Contacts
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<ContactUserLink> ContactUserLinks => Set<ContactUserLink>();

    // User Badges
    public DbSet<UserBadge> UserBadges => Set<UserBadge>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // GLOBAL SNAKE_CASE CONVENTION
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            // Table name → snake_case
            var tableName = entity.GetTableName();
            if (!string.IsNullOrEmpty(tableName))
                entity.SetTableName(tableName.ToSnakeCase());

            // All columns → snake_case
            foreach (var property in entity.GetProperties())
            {
                var columnName = property.GetColumnName();
                if (!string.IsNullOrEmpty(columnName))
                    property.SetColumnName(columnName.ToSnakeCase());
            }

            // Keys, FKs, Indexes → snake_case
            foreach (var key in entity.GetKeys())
                key.SetName(key.GetName()?.ToSnakeCase());

            foreach (var fk in entity.GetForeignKeys())
                fk.SetConstraintName(fk.GetConstraintName()?.ToSnakeCase());

            foreach (var index in entity.GetIndexes())
                index.SetDatabaseName(index.GetDatabaseName()?.ToSnakeCase());
        }

        // ---------- Users ----------
        modelBuilder.Entity<AppUser>(e =>
        {
            e.ToTable("app_user");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Email).HasColumnName("email").IsRequired().HasMaxLength(255);
            e.Property(x => x.FirstName).HasColumnName("first_name");
            e.Property(x => x.LastName).HasColumnName("last_name");
            e.Property(x => x.Phone).HasColumnName("phone");
            e.Property(x => x.JobTitle).HasColumnName("job_title");
            e.Property(x => x.Bio).HasColumnName("bio");
            e.Property(x => x.DefaultHomeView).HasColumnName("default_home_view");
            e.Property(x => x.CrmFocus).HasColumnName("crm_focus");
            e.Property(x => x.PasswordHash).HasColumnName("password_hash").IsRequired();
            e.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<AppRole>(e =>
        {
            e.ToTable("app_role");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
            e.Property(x => x.Name).HasColumnName("name").IsRequired();
            e.Property(x => x.Description).HasColumnName("description");
            e.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<UserRole>(e =>
        {
            e.ToTable("user_role");
            e.HasKey(x => new { x.UserId, x.RoleId });
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.RoleId).HasColumnName("role_id");
            e.HasOne(x => x.User).WithMany(u => u.UserRoles).HasForeignKey(x => x.UserId);
            e.HasOne(x => x.Role).WithMany(r => r.UserRoles).HasForeignKey(x => x.RoleId);
        });

        // ---------- Groups ----------
        modelBuilder.Entity<AppGroup>(e =>
        {
            e.ToTable("app_group");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Name).HasColumnName("name").IsRequired().HasMaxLength(150);
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.Visibility).HasColumnName("visibility").HasMaxLength(20);
            e.Property(x => x.CreatedBy).HasColumnName("created_by").IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.Property(x => x.ParentGroupId).HasColumnName("parent_group_id");

            // Note: Les propriétés de lock (IsLocked, LockedBy, LockedAt, LockReason) 
            // sont commentées dans AppGroup.cs car les colonnes n'existent pas dans la base actuelle

            e.HasOne(x => x.Creator).WithMany().HasForeignKey(x => x.CreatedBy);
            e.HasOne(x => x.ParentGroup).WithMany().HasForeignKey(x => x.ParentGroupId);
            e.HasIndex(x => x.Name);
        });

        modelBuilder.Entity<GroupMember>(e =>
        {
            e.ToTable("group_member");
            e.HasKey(x => new { x.GroupId, x.UserId });
            e.Property(x => x.GroupId).HasColumnName("group_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.RoleInGroup).HasColumnName("role_in_group").HasMaxLength(20);
            e.Property(x => x.JoinedAt).HasColumnName("joined_at");

            e.HasOne(x => x.Group).WithMany(g => g.Members).HasForeignKey(x => x.GroupId);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        // ---------- Interactions ----------
        modelBuilder.Entity<Interaction>(e =>
        {
            e.ToTable("interaction");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Content).HasColumnName("content");
            e.Property(x => x.Subject).HasColumnName("subject");
            e.Property(x => x.CreatedBy).HasColumnName("created_by"); // Nullable selon la base
            e.Property(x => x.GroupId).HasColumnName("group_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.Property(x => x.OccurredAt).HasColumnName("occurred_at");
            e.Property(x => x.WorkflowStatus).HasColumnName("workflow_status").HasDefaultValue("pending");

            // Colonnes de lock absentes du dump actuel → on ignore pour éviter les erreurs
            e.Ignore(x => x.IsLocked);
            e.Ignore(x => x.LockedBy);
            e.Ignore(x => x.LockedAt);
            e.Ignore(x => x.LockReason);

            e.HasOne(x => x.Creator).WithMany().HasForeignKey(x => x.CreatedBy);
            e.HasOne(x => x.Group).WithMany().HasForeignKey(x => x.GroupId);
            e.HasIndex(x => x.CreatedAt);
            e.HasIndex(x => x.OccurredAt);
        });

        modelBuilder.Entity<InteractionType>(e =>
        {
            e.ToTable("interaction_type");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Code).HasColumnName("code").IsRequired().HasMaxLength(50);
            e.Property(x => x.Label).HasColumnName("label").IsRequired().HasMaxLength(150);
            e.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            e.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<InteractionTypeLink>(e =>
        {
            e.ToTable("interaction_type_link");
            e.HasKey(x => new { x.InteractionId, x.InteractionTypeId });
            e.Property(x => x.InteractionId).HasColumnName("interaction_id");
            e.Property(x => x.InteractionTypeId).HasColumnName("interaction_type_id");

            e.HasOne(x => x.Interaction).WithMany(i => i.TypeLinks).HasForeignKey(x => x.InteractionId);
            e.HasOne(x => x.InteractionType).WithMany(t => t.TypeLinks).HasForeignKey(x => x.InteractionTypeId);
        });

        modelBuilder.Entity<InteractionParticipant>(e =>
        {
            e.ToTable("interaction_participant");
            e.HasKey(x => new { x.InteractionId, x.UserId });
            e.Property(x => x.InteractionId).HasColumnName("interaction_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.ParticipantRole).HasColumnName("participant_role").HasMaxLength(50).HasDefaultValue("attendee");
            e.Property(x => x.AddedAt).HasColumnName("added_at");

            e.HasOne(x => x.Interaction).WithMany(i => i.Participants).HasForeignKey(x => x.InteractionId);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
            e.HasIndex(x => x.UserId);
        });

        // ---------- Messages ----------
        modelBuilder.Entity<Message>(e =>
        {
            e.ToTable("message");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AuthorId).HasColumnName("author_id"); // Nullable selon la base
            e.Property(x => x.SenderId).HasColumnName("sender_id"); // Nullable selon la base
            e.Property(x => x.InteractionId).HasColumnName("interaction_id");
            e.Property(x => x.GroupId).HasColumnName("group_id");
            e.Property(x => x.Subject).HasColumnName("subject").HasMaxLength(255);
            e.Property(x => x.Body).HasColumnName("body").IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.ReplyToMessageId).HasColumnName("reply_to_message_id");

            e.HasOne(x => x.Author).WithMany().HasForeignKey(x => x.AuthorId);
            e.HasOne(x => x.Sender).WithMany().HasForeignKey(x => x.SenderId);
            e.HasOne(x => x.Interaction).WithMany().HasForeignKey(x => x.InteractionId);
            e.HasOne(x => x.Group).WithMany().HasForeignKey(x => x.GroupId);
            e.HasOne(x => x.ReplyToMessage).WithMany().HasForeignKey(x => x.ReplyToMessageId);
            e.HasIndex(x => x.CreatedAt);
        });

        modelBuilder.Entity<MessageReceipt>(e =>
        {
            e.ToTable("message_receipt");
            e.HasKey(x => new { x.MessageId, x.RecipientId });
            e.Property(x => x.MessageId).HasColumnName("message_id");
            e.Property(x => x.RecipientId).HasColumnName("user_id");
            e.Property(x => x.DeliveredAt).HasColumnName("delivered_at");
            e.Property(x => x.SeenAt).HasColumnName("seen_at"); // date/heure de vue

            e.HasOne(x => x.Message).WithMany(m => m.Receipts).HasForeignKey(x => x.MessageId);
            e.HasOne(x => x.Recipient).WithMany().HasForeignKey(x => x.RecipientId);
        });

        // ---------- Notes ----------
        modelBuilder.Entity<Note>(e =>
        {
            e.ToTable("note");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Title).HasColumnName("title").IsRequired().HasMaxLength(200);
            e.Property(x => x.Content).HasColumnName("content");
            e.Property(x => x.CreatedBy).HasColumnName("created_by").IsRequired();
            e.Property(x => x.RelatedUserId).HasColumnName("related_user_id");
            e.Property(x => x.RelatedGroupId).HasColumnName("related_group_id");
            e.Property(x => x.RelatedInteractionId).HasColumnName("related_interaction_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");

            e.HasOne(x => x.Creator).WithMany().HasForeignKey(x => x.CreatedBy);
            e.HasOne(x => x.RelatedUser).WithMany().HasForeignKey(x => x.RelatedUserId);
            e.HasOne(x => x.RelatedGroup).WithMany().HasForeignKey(x => x.RelatedGroupId);
            e.HasOne(x => x.RelatedInteraction).WithMany().HasForeignKey(x => x.RelatedInteractionId);
            e.HasIndex(x => x.CreatedAt);
        });

        // ---------- Reminders ----------
        modelBuilder.Entity<Reminder>(e =>
        {
            e.ToTable("reminder");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasColumnName("title").IsRequired().HasMaxLength(200);
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.CreatedBy).HasColumnName("created_by").IsRequired();
            e.Property(x => x.AssignedTo).HasColumnName("assigned_to").IsRequired();
            e.Property(x => x.RelatedUserId).HasColumnName("related_user_id");
            e.Property(x => x.RelatedGroupId).HasColumnName("related_group_id");
            e.Property(x => x.RelatedInteractionId).HasColumnName("related_interaction_id");
            e.Property(x => x.DueAt).HasColumnName("due_at");
            e.Property(x => x.ReminderDate).HasColumnName("reminder_date").IsRequired();
            e.Property(x => x.ReminderTime).HasColumnName("reminder_time").IsRequired();
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(20);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");

            e.HasOne(x => x.Creator).WithMany().HasForeignKey(x => x.CreatedBy);
            e.HasOne(x => x.Assignee).WithMany().HasForeignKey(x => x.AssignedTo);
            e.HasOne(x => x.RelatedUser).WithMany().HasForeignKey(x => x.RelatedUserId);
            e.HasOne(x => x.RelatedGroup).WithMany().HasForeignKey(x => x.RelatedGroupId);
            e.HasOne(x => x.RelatedInteraction).WithMany().HasForeignKey(x => x.RelatedInteractionId);

            e.HasIndex(x => new { x.AssignedTo, x.DueAt });
            e.HasIndex(x => x.Status);
        });

        // ---------- Objective ----------
        modelBuilder.Entity<Objective>(e =>
        {
            e.ToTable("objective");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Title).HasColumnName("title").IsRequired().HasMaxLength(200);
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.DueDate).HasColumnName("due_date");
            e.Property(x => x.Priority).HasColumnName("priority").HasMaxLength(20).HasDefaultValue("medium");
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(20).HasDefaultValue("todo");
            e.Property(x => x.AssigneeId).HasColumnName("assignee_id");
            e.Property(x => x.CreatedBy).HasColumnName("created_by").IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.Property(x => x.CompletedAt).HasColumnName("completed_at");

            e.HasOne(x => x.Assignee).WithMany().HasForeignKey(x => x.AssigneeId);
            e.HasOne(x => x.Creator).WithMany().HasForeignKey(x => x.CreatedBy);
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.AssigneeId);
            e.HasIndex(x => x.CreatedBy);
        });

        // ---------- ActivityLog ----------
        modelBuilder.Entity<ActivityLog>(e =>
        {
            e.ToTable("activity_log");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.OccurredAt).HasColumnName("occurred_at");
            e.Property(x => x.UserId).HasColumnName("user_id");
            
            // Mapping selon la structure réelle de la base de données
            // La base a: action_type, description, metadata (jsonb), interaction_id
            e.Property(x => x.Action).HasColumnName("action_type").IsRequired();
            
            // Entity et EntityId n'existent pas dans la base
            // On les stockera dans metadata (jsonb) via le service
            e.Ignore(x => x.Entity);
            e.Ignore(x => x.EntityId);
            
            // MetadataJson vers metadata (jsonb)
            e.Property(x => x.MetadataJson)
                .HasColumnName("metadata")
                .HasColumnType("jsonb");

            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
            e.HasIndex(x => x.OccurredAt);
        });

        // ---------- Product ----------
        modelBuilder.Entity<Product>(e =>
        {
            e.ToTable("product");
            e.HasKey(x => x.Id);
            e.Property(x => x.Sku).HasColumnName("sku").IsRequired().HasMaxLength(64);
            e.Property(x => x.Name).HasColumnName("name").IsRequired().HasMaxLength(200);
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.UnitPrice).HasColumnName("unit_price").HasColumnType("decimal(18,2)");
            e.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(8);
            e.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            e.Property(x => x.QuantityOnHand).HasColumnName("stock_quantity").HasDefaultValue(0);
            e.Property(x => x.ReorderThreshold).HasColumnName("low_stock_threshold").HasDefaultValue(10);
            e.Property(x => x.OwnerId).HasColumnName("owner_id").IsRequired();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.Sku).IsUnique();
            e.HasIndex(x => x.Name);
            e.HasIndex(x => x.OwnerId);

            e.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerId);
        });

        // ---------- Deal ----------
        modelBuilder.Entity<Deal>(e =>
        {
            e.ToTable("deal");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasColumnName("title").IsRequired().HasMaxLength(200);
            e.Property(x => x.OwnerId).HasColumnName("owner_id").IsRequired();
            e.Property(x => x.CustomerId).HasColumnName("customer_id");
            e.Property(x => x.Stage).HasColumnName("stage").HasMaxLength(32);
            e.Property(x => x.Amount).HasColumnName("amount").HasColumnType("decimal(18,2)");
            e.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(8);
            e.Property(x => x.CloseDate).HasColumnName("close_date");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");

            e.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerId);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);

            e.HasIndex(x => x.Stage);
            e.HasIndex(x => x.OwnerId);
            e.HasIndex(x => x.CloseDate);
        });

        // ---------- DealItem ----------
        modelBuilder.Entity<DealItem>(e =>
        {
            e.ToTable("deal_item");
            e.HasKey(x => new { x.DealId, x.ProductId });
            e.Property(x => x.DealId).HasColumnName("deal_id");
            e.Property(x => x.ProductId).HasColumnName("product_id");
            e.Property(x => x.UnitPrice).HasColumnName("unit_price").HasColumnType("decimal(18,2)");
            e.Property(x => x.Quantity).HasColumnName("quantity");
            e.Property(x => x.LineTotal).HasColumnName("line_total").HasColumnType("decimal(18,2)");

            e.HasOne(x => x.Deal).WithMany(d => d.Items).HasForeignKey(x => x.DealId);
            e.HasOne(x => x.Product).WithMany(p => p.DealItems).HasForeignKey(x => x.ProductId);
        });

        // =========================
        //      AJOUTS EXTERNES
        // =========================

        // ---------- Orders ----------
        modelBuilder.Entity<Order>(e =>
        {
            e.ToTable("orders");
            e.HasKey(x => x.Id);
            e.Property(x => x.CustomerId).HasColumnName("client_id").IsRequired();
            e.Property(x => x.CreatedBy).HasColumnName("created_by").IsRequired();
            e.Property(x => x.TotalAmount).HasColumnName("total_amount").HasColumnType("decimal(18,2)");
            e.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(8);
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(20);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");

            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
            e.HasOne(x => x.Creator).WithMany().HasForeignKey(x => x.CreatedBy);
            e.HasIndex(x => new { x.CustomerId, x.CreatedAt });
            e.HasIndex(x => x.CreatedBy);
        });

        modelBuilder.Entity<OrderItem>(e =>
        {
            e.ToTable("order_items");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.OrderId).HasColumnName("order_id");
            e.Property(x => x.ProductId).HasColumnName("product_id");
            e.Property(x => x.UnitPrice).HasColumnName("unit_price").HasColumnType("numeric");
            e.Property(x => x.Quantity).HasColumnName("quantity").HasColumnType("numeric");
            e.Property(x => x.TotalPrice).HasColumnName("total_price").HasColumnType("numeric");

            e.HasOne(x => x.Order).WithMany(o => o.Items).HasForeignKey(x => x.OrderId);
            e.HasOne(x => x.Product).WithMany(p => p.OrderItems).HasForeignKey(x => x.ProductId);
        });

        // ---------- CustomerFeedback ----------
        modelBuilder.Entity<CustomerFeedback>(e =>
        {
            e.ToTable("reviews");
            e.HasKey(x => x.Id);
            e.Property(x => x.CustomerId).HasColumnName("customer_id").IsRequired();
            e.Property(x => x.OrderId).HasColumnName("order_id");
            e.Property(x => x.Rating).HasColumnName("rating");
            e.Property(x => x.Comment).HasColumnName("comment");
            e.Property(x => x.Sentiment).HasColumnName("sentiment").HasMaxLength(16);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");

            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
            e.HasOne(x => x.Order).WithMany().HasForeignKey(x => x.OrderId);
            e.HasIndex(x => new { x.CustomerId, x.CreatedAt });
        });

        // ---------- Ticket ----------
        modelBuilder.Entity<Ticket>(e =>
        {
            e.ToTable("ticket");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasColumnName("title").IsRequired().HasMaxLength(200);
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(20);
            e.Property(x => x.OpenedBy).HasColumnName("opened_by").IsRequired();
            e.Property(x => x.AssignedTo).HasColumnName("assigned_to");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");

            e.HasOne(x => x.OpenedByUser).WithMany().HasForeignKey(x => x.OpenedBy);
            e.HasOne(x => x.Assignee).WithMany().HasForeignKey(x => x.AssignedTo);
            e.HasIndex(x => x.Status);
        });

        // ---------- Chat ----------
        modelBuilder.Entity<ChatSession>(e =>
        {
            e.ToTable("support_conversations");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CustomerId).HasColumnName("client_id").IsRequired();
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(20).HasDefaultValue("active");
            e.Property(x => x.IsClosed).HasColumnName("transferred_to_human").HasDefaultValue(false);
            e.Property(x => x.AssignedAgentId).HasColumnName("assigned_agent_id");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.Property(x => x.ClosedAt).HasColumnName("closed_at");
            e.Property(x => x.ClosedBy).HasColumnName("closed_by");

            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
            e.HasIndex(x => new { x.CustomerId, x.IsClosed });
        });

        modelBuilder.Entity<ChatMessage>(e =>
        {
            e.ToTable("support_messages");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SessionId).HasColumnName("conversation_id");
            e.Property(x => x.SenderType).HasColumnName("sender_type").HasMaxLength(16); // client|agent|bot
            e.Property(x => x.SenderId).HasColumnName("sender_id");                      // nullable si bot
            e.Property(x => x.Text).HasColumnName("content");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");

            e.HasOne(x => x.Session).WithMany(s => s.Messages).HasForeignKey(x => x.SessionId);
            e.HasIndex(x => new { x.SessionId, x.CreatedAt });
        });

        // ---------- Contacts ----------
        modelBuilder.Entity<Contact>(e =>
        {
            e.ToTable("contacts");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.FirstName).HasColumnName("first_name").IsRequired();
            e.Property(x => x.LastName).HasColumnName("last_name");
            e.Property(x => x.Email).HasColumnName("email");
            e.Property(x => x.Phone).HasColumnName("phone");
            e.Property(x => x.Company).HasColumnName("company");
            e.Property(x => x.AddressLine1).HasColumnName("address_line1");
            e.Property(x => x.AddressLine2).HasColumnName("address_line2");
            e.Property(x => x.City).HasColumnName("city");
            e.Property(x => x.PostalCode).HasColumnName("postal_code");
            e.Property(x => x.Country).HasColumnName("country");
            e.Property(x => x.Notes).HasColumnName("notes");
            e.Property(x => x.OwnerId).HasColumnName("owner_id").IsRequired();
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.IsActive).HasColumnName("is_active").HasDefaultValue(true);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => x.OwnerId);
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => x.IsActive);

            e.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerId);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });

        modelBuilder.Entity<ContactUserLink>(e =>
        {
            e.ToTable("contact_user_link");
            e.HasKey(x => new { x.ContactId, x.UserId });
            e.Property(x => x.ContactId).HasColumnName("contact_id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.LinkedAt).HasColumnName("linked_at");
            e.Property(x => x.LinkedBy).HasColumnName("linked_by");

            e.HasOne(x => x.Contact).WithMany(c => c.UserLinks).HasForeignKey(x => x.ContactId);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
            e.HasOne(x => x.Linker).WithMany().HasForeignKey(x => x.LinkedBy);
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => x.ContactId);
        });

        // ---------- UserBadge ----------
        modelBuilder.Entity<UserBadge>(e =>
        {
            e.ToTable("user_badge");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.UserId).HasColumnName("user_id");
            e.Property(x => x.BadgeType).HasColumnName("badge_type").HasMaxLength(50);
            e.Property(x => x.AwardedAt).HasColumnName("awarded_at");
            e.Property(x => x.AwardedBy).HasColumnName("awarded_by");
            e.Property(x => x.Reason).HasColumnName("reason");
            e.Property(x => x.Active).HasColumnName("active").HasDefaultValue(true);

            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
            e.HasOne(x => x.Awarder).WithMany().HasForeignKey(x => x.AwardedBy);
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => x.BadgeType);
        });

        // ---------- AppSettings ----------
        modelBuilder.Entity<AppSettings>(e =>
        {
            e.ToTable("app_settings");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Key).HasColumnName("key").IsRequired().HasMaxLength(100);
            e.Property(x => x.Value).HasColumnName("value").IsRequired();
            e.Property(x => x.Category).HasColumnName("category").HasMaxLength(50);
            e.Property(x => x.Description).HasColumnName("description");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.UpdatedAt).HasColumnName("updated_at");
            e.HasIndex(x => x.Key).IsUnique();
            e.HasIndex(x => x.Category);
        });
    }
}
