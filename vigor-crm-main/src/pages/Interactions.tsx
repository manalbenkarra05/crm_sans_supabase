import React, { useState, useEffect, useCallback } from 'react';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { Badge } from '@/components/ui/badge';
import { Input } from '@/components/ui/input';
import { Textarea } from '@/components/ui/textarea';
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogTrigger, DialogDescription } from '@/components/ui/dialog';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Phone, Mail, Bell, Calendar, Plus, Search, Filter, Loader2, MessageSquare, AlertCircle, Users, Trash2, Eye } from 'lucide-react';
import { useToast } from '@/hooks/use-toast';
import { useAuth } from '@/contexts/AuthContext';
import api from '@/lib/api';
import { MessageThread } from '@/components/MessageThread';

interface InteractionItem {
  id: string;
  content?: string;
  groupId?: string;
  groupName?: string;
  createdBy?: string;
  types: string[];
  createdAt?: string;
  updatedAt?: string;
  creatorFirstName?: string;
  creatorLastName?: string;
  workflowStatus?: string;
}

interface Group {
  id: string;
  name: string;
  description?: string;
}

type InteractionApiResponse = {
  id: string;
  content?: string;
  groupId?: string;
  createdBy?: string;
  types?: string[];
  createdAt?: string;
  updatedAt?: string;
  creatorFirstName?: string;
  creatorLastName?: string;
  workflowStatus?: string;
};

const interactionTypeOptions = [
  { code: 'call', label: 'Appel' },
  { code: 'email', label: 'Email' },
  { code: 'notification', label: 'Notification' },
  { code: 'meeting', label: 'Réunion' },
  { code: 'note', label: 'Note interne' }
];

export default function Interactions() {
  const [interactions, setInteractions] = useState<InteractionItem[]>([]);
  const [groups, setGroups] = useState<Group[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [isLoadingGroups, setIsLoadingGroups] = useState(false);
  const [activeTab, setActiveTab] = useState('all');
  const [searchTerm, setSearchTerm] = useState('');
  const [isCreateDialogOpen, setIsCreateDialogOpen] = useState(false);
  const [selectedMeetingId, setSelectedMeetingId] = useState<string | null>(null);
  const [selectedMeetingCreatorId, setSelectedMeetingCreatorId] = useState<string | null>(null);
  const [selectedMeetingStatus, setSelectedMeetingStatus] = useState<string | null>(null);
  const [showMeetingThread, setShowMeetingThread] = useState(false);
  const [selectedInteractionForDetail, setSelectedInteractionForDetail] = useState<InteractionItem | null>(null);
  const [isDetailDialogOpen, setIsDetailDialogOpen] = useState(false);
  const [detailEmailBody, setDetailEmailBody] = useState('');
  const [newInteraction, setNewInteraction] = useState({
    content: '',
    subject: '',
    typeCode: '',
    groupId: '',
    occurredAt: new Date().toISOString().slice(0, 16),
    // Pour email
    toUserId: '',
    toContactId: '',
    emailBody: '',
    // Pour appel
    withUserId: '',
    withContactId: '',
    callNotes: '',
    // Pour réunion
    selectedUserIds: [] as string[],
    selectedContactIds: [] as string[],
    meetingGroupName: ''
  });
  const [contacts, setContacts] = useState<any[]>([]);
  const [users, setUsers] = useState<any[]>([]);
  const [isLoadingContacts, setIsLoadingContacts] = useState(false);
  const [errors, setErrors] = useState<Record<string, string>>({});
  const { toast } = useToast();
  const { user } = useAuth();

  const loadGroups = useCallback(async () => {
    try {
      setIsLoadingGroups(true);
      const response = await api.get('/groups', { params: { pageSize: 200 } });
      const payload = Array.isArray(response.data)
        ? response.data
        : response.data?.items ?? [];
      setGroups(payload as Group[]);
    } catch (error) {
      console.error('Error loading groups:', error);
    } finally {
      setIsLoadingGroups(false);
    }
  }, []);

  const loadInteractions = useCallback(async () => {
    try {
      setIsLoading(true);
      const [interactionsResponse, groupsResponse] = await Promise.all([
        api.get('/interactions', { params: { pageSize: 100 } }),
        api.get('/groups', { params: { pageSize: 200 } })
      ]);
      
      const payload = Array.isArray(interactionsResponse.data)
        ? interactionsResponse.data
        : interactionsResponse.data?.items ?? [];

      const groupsPayload = Array.isArray(groupsResponse.data)
        ? groupsResponse.data
        : groupsResponse.data?.items ?? [];
      
      const groupsMap = new Map((groupsPayload as Group[]).map(g => [g.id, g.name]));

      const normalized: InteractionItem[] = (payload as InteractionApiResponse[]).map((interaction) => ({
        id: interaction.id,
        content: interaction.content ?? '',
        groupId: interaction.groupId,
        createdBy: interaction.createdBy,
        groupName: interaction.groupId ? groupsMap.get(interaction.groupId) : undefined,
        types: interaction.types ?? [],
        createdAt: interaction.createdAt,
        updatedAt: interaction.updatedAt,
        creatorFirstName: interaction.creatorFirstName,
        creatorLastName: interaction.creatorLastName,
        workflowStatus: interaction.workflowStatus
      }));

      setInteractions(normalized);
      setGroups(groupsPayload as Group[]);
    } catch (error) {
      toast({
        title: "Erreur",
        description: "Impossible de charger les interactions",
        variant: "destructive"
      });
    } finally {
      setIsLoading(false);
    }
  }, [toast]);

  useEffect(() => {
    loadInteractions();
  }, [loadInteractions]);

  useEffect(() => {
    if (isCreateDialogOpen) {
      loadGroups();
      loadContactsAndUsers();
    }
  }, [isCreateDialogOpen, loadGroups]);

  const loadContactsAndUsers = useCallback(async () => {
    try {
      setIsLoadingContacts(true);
      const [contactsResponse, usersResponse] = await Promise.all([
        api.get('/contacts', { params: { pageSize: 200, active: true } }),
        api.get('/users', { params: { pageSize: 200, active: true } })
      ]);
      
      const contactsPayload = Array.isArray(contactsResponse.data)
        ? contactsResponse.data
        : contactsResponse.data?.items ?? [];
      const usersPayload = Array.isArray(usersResponse.data)
        ? usersResponse.data
        : usersResponse.data?.items ?? [];
      
      setContacts(contactsPayload);
      setUsers(usersPayload);
    } catch (error) {
      console.error('Error loading contacts/users:', error);
    } finally {
      setIsLoadingContacts(false);
    }
  }, []);

  const getInteractionIcon = (type: string) => {
    switch (type) {
      case 'call': return <Phone className="h-4 w-4" />;
      case 'email': return <Mail className="h-4 w-4" />;
      case 'notification': return <Bell className="h-4 w-4" />;
      case 'meeting': return <Calendar className="h-4 w-4" />;
      default: return <Bell className="h-4 w-4" />;
    }
  };

  // Derive a robust type code even if interaction_type_link is empty
  const getTypeCode = (interaction: InteractionItem): string => {
    return interaction.types?.[0] || 'note';
  };

  const getTypeLabel = (code: string) => {
    return interactionTypeOptions.find((option) => option.code === code)?.label || 'Note';
  };

  const filteredInteractions = interactions.filter((interaction) => {
    const search = searchTerm.toLowerCase();
    const matchesSearch =
      (interaction.content || '').toLowerCase().includes(search) ||
      `${interaction.creatorFirstName ?? ''} ${interaction.creatorLastName ?? ''}`.toLowerCase().includes(search);
    const code = getTypeCode(interaction);
    const matchesTab = activeTab === 'all' || code === activeTab;
    return matchesSearch && matchesTab;
  });

  const validateForm = (): boolean => {
    const newErrors: Record<string, string> = {};
    
    if (!newInteraction.typeCode) {
      newErrors.typeCode = 'Le type d\'interaction est requis';
    }
    
    if (newInteraction.typeCode === 'email') {
      if (!newInteraction.subject?.trim()) {
        newErrors.subject = 'Le sujet est requis pour un email';
      }
      if (!newInteraction.emailBody?.trim()) {
        newErrors.emailBody = 'Le corps de l\'email est requis';
      }
      if (!newInteraction.toUserId && !newInteraction.toContactId) {
        newErrors.recipient = 'Vous devez sélectionner un destinataire';
      }
    } else if (newInteraction.typeCode === 'call') {
      if (!newInteraction.withUserId && !newInteraction.withContactId) {
        newErrors.recipient = 'Vous devez sélectionner un contact pour l\'appel';
      }
    } else if (newInteraction.typeCode === 'meeting') {
      if (!newInteraction.meetingGroupName?.trim()) {
        newErrors.meetingGroupName = 'Le nom du groupe est requis';
      }
      if (newInteraction.selectedUserIds.length === 0 && newInteraction.selectedContactIds.length === 0) {
        newErrors.participants = 'Vous devez sélectionner au moins un participant';
      }
    } else {
      if (!newInteraction.content?.trim()) {
        newErrors.content = 'Le contenu est requis';
      }
    }
    
    if (newInteraction.content && newInteraction.content.length > 4000) {
      newErrors.content = 'Le contenu ne peut pas dépasser 4000 caractères';
    }
    
    setErrors(newErrors);
    return Object.keys(newErrors).length === 0;
  };

  const handleCreateInteraction = async () => {
    if (!validateForm()) {
      toast({
        title: "Erreur de validation",
        description: "Veuillez corriger les erreurs dans le formulaire",
        variant: "destructive"
      });
      return;
    }

    try {
      if (newInteraction.typeCode === 'email') {
        // Utiliser l'endpoint spécifique pour les emails
        await api.post('/employee/interactions/emails', {
          toUserId: newInteraction.toUserId || undefined,
          toContactId: newInteraction.toContactId || undefined,
          subject: newInteraction.subject,
          body: newInteraction.emailBody,
          occurredAt: newInteraction.occurredAt ? new Date(newInteraction.occurredAt).toISOString() : undefined
        });
      } else if (newInteraction.typeCode === 'call') {
        // Utiliser l'endpoint spécifique pour les appels
        await api.post('/employee/interactions/calls', {
          withUserId: newInteraction.withUserId || undefined,
          withContactId: newInteraction.withContactId || undefined,
          subject: newInteraction.subject || undefined,
          notes: newInteraction.callNotes || undefined,
          occurredAt: newInteraction.occurredAt ? new Date(newInteraction.occurredAt).toISOString() : undefined
        });
      } else if (newInteraction.typeCode === 'meeting') {
        // Créer d'abord le groupe avec les participants
        const groupResponse = await api.post('/employee/interactions/meetings/groups', {
          name: newInteraction.meetingGroupName,
          description: newInteraction.content || undefined,
          visibility: 'private',
          userIds: newInteraction.selectedUserIds.length > 0 ? newInteraction.selectedUserIds : undefined,
          contactIds: newInteraction.selectedContactIds.length > 0 ? newInteraction.selectedContactIds : undefined
        });
        
        const groupId = groupResponse.data.groupId;
        
        // Créer l'interaction de réunion liée au groupe
        const payload: any = {
          content: newInteraction.content || undefined,
          subject: newInteraction.subject || undefined,
          types: ['meeting'],
          groupId: groupId,
          occurredAt: newInteraction.occurredAt ? new Date(newInteraction.occurredAt).toISOString() : undefined
        };

        await api.post('/interactions', payload);
      } else {
        // Pour les autres types (notification, etc.)
        const payload: any = {
          content: newInteraction.content || undefined,
          subject: newInteraction.subject || undefined,
          types: newInteraction.typeCode ? [newInteraction.typeCode] : undefined,
          occurredAt: newInteraction.occurredAt ? new Date(newInteraction.occurredAt).toISOString() : undefined
        };

        if (newInteraction.groupId && newInteraction.groupId.trim() !== '') {
          payload.groupId = newInteraction.groupId;
        }

        await api.post('/interactions', payload);
      }
      
      setNewInteraction({ 
        content: '', 
        subject: '',
        typeCode: '', 
        groupId: '',
        occurredAt: new Date().toISOString().slice(0, 16),
        toUserId: '',
        toContactId: '',
        emailBody: '',
        withUserId: '',
        withContactId: '',
        callNotes: '',
        selectedUserIds: [],
        selectedContactIds: [],
        meetingGroupName: ''
      });
      setErrors({});
      setIsCreateDialogOpen(false);
      await loadInteractions();
      
      toast({
        title: "Interaction créée",
        description: "La nouvelle interaction a été ajoutée avec succès."
      });
    } catch (error: any) {
      const errorMessage = error?.response?.data?.message || error?.message || "Impossible de créer l'interaction";
      toast({
        title: "Erreur",
        description: errorMessage,
        variant: "destructive"
      });
    }
  };

  const handleOpenMeeting = (interaction: InteractionItem) => {
    if (!interaction.groupId) {
      toast({
        title: "Informations manquantes",
        description: "Ce fil de discussion n'est pas associé à un groupe.",
        variant: "destructive"
      });
      return;
    }
    setSelectedMeetingId(interaction.id);
    setSelectedMeetingCreatorId(interaction.createdBy ?? null);
    setSelectedMeetingStatus(interaction.workflowStatus ?? null);
    setShowMeetingThread(true);
  };

  const handleOpenDetail = async (interaction: InteractionItem) => {
    setSelectedInteractionForDetail(interaction);
    const typeCode = getTypeCode(interaction);
    if (typeCode === 'email') {
      try {
        const response = await api.get<any[]>(`/employee/interactions/meetings/interactions/${interaction.id}/messages`, {
          params: { pageSize: 1 }
        });
        const first = Array.isArray(response.data) && response.data.length > 0 ? response.data[0] : null;
        setDetailEmailBody(first?.body || '');
      } catch {
        setDetailEmailBody('');
      }
    } else {
      setDetailEmailBody('');
    }
    setIsDetailDialogOpen(true);
  };

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <div>
          <h1 className="text-3xl font-bold text-foreground">Interactions</h1>
          <p className="text-muted-foreground">Gérez vos appels, emails, notifications et réunions</p>
        </div>
        <Dialog open={isCreateDialogOpen} onOpenChange={setIsCreateDialogOpen}>
          <DialogTrigger asChild>
            <Button className="bg-primary hover:bg-primary/90">
              <Plus className="h-4 w-4 mr-2" />
              Nouvelle interaction
            </Button>
          </DialogTrigger>
          <DialogContent className="max-w-2xl max-h-[90vh] overflow-y-auto">
            <DialogHeader>
              <DialogTitle>Créer une nouvelle interaction</DialogTitle>
              <DialogDescription>
                Enregistrez une nouvelle interaction avec les informations appropriées
              </DialogDescription>
            </DialogHeader>
            <div className="space-y-4">
              <div>
                <Label htmlFor="typeCode" className="flex items-center gap-2">
                  Type d'interaction <span className="text-destructive">*</span>
                </Label>
                <Select 
                  value={newInteraction.typeCode}
                  onValueChange={(value) => {
                    setNewInteraction({
                      ...newInteraction, 
                      typeCode: value,
                      // Reset type-specific fields when changing type
                      toUserId: '',
                      toContactId: '',
                      withUserId: '',
                      withContactId: '',
                      emailBody: '',
                      callNotes: '',
                      selectedUserIds: [],
                      selectedContactIds: [],
                      meetingGroupName: ''
                    });
                    setErrors({...errors, typeCode: ''});
                  }}
                >
                  <SelectTrigger className={errors.typeCode ? 'border-destructive' : ''}>
                    <SelectValue placeholder="Choisir un type" />
                  </SelectTrigger>
                  <SelectContent>
                    {interactionTypeOptions.map((type) => (
                      <SelectItem key={type.code} value={type.code}>
                        {type.label}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
                {errors.typeCode && (
                  <p className="text-sm text-destructive mt-1 flex items-center gap-1">
                    <AlertCircle className="h-3 w-3" />
                    {errors.typeCode}
                  </p>
                )}
              </div>

              {/* Formulaire pour Email */}
              {newInteraction.typeCode === 'email' && (
                <>
                  <div>
                    <Label htmlFor="recipient">Destinataire <span className="text-destructive">*</span></Label>
                    <div className="grid grid-cols-2 gap-2">
                      <Select
                        value={newInteraction.toUserId || 'none'}
                        onValueChange={(value) => {
                          setNewInteraction({
                            ...newInteraction,
                            toUserId: value === 'none' ? '' : value,
                            toContactId: value !== 'none' ? '' : newInteraction.toContactId
                          });
                          setErrors({...errors, recipient: ''});
                        }}
                      >
                        <SelectTrigger>
                          <SelectValue placeholder="Utilisateur" />
                        </SelectTrigger>
                        <SelectContent>
                          <SelectItem value="none">Aucun utilisateur</SelectItem>
                          {users.map((user) => (
                            <SelectItem key={user.id} value={user.id}>
                              {user.firstName} {user.lastName} ({user.email})
                            </SelectItem>
                          ))}
                        </SelectContent>
                      </Select>
                      <Select
                        value={newInteraction.toContactId || 'none'}
                        onValueChange={(value) => {
                          setNewInteraction({
                            ...newInteraction,
                            toContactId: value === 'none' ? '' : value,
                            toUserId: value !== 'none' ? '' : newInteraction.toUserId
                          });
                          setErrors({...errors, recipient: ''});
                        }}
                      >
                        <SelectTrigger>
                          <SelectValue placeholder="Contact" />
                        </SelectTrigger>
                        <SelectContent>
                          <SelectItem value="none">Aucun contact</SelectItem>
                          {contacts.map((contact) => (
                            <SelectItem key={contact.id} value={contact.id}>
                              {contact.firstName || contact.first_name} {contact.lastName || contact.last_name} ({contact.email})
                            </SelectItem>
                          ))}
                        </SelectContent>
                      </Select>
                    </div>
                    {errors.recipient && (
                      <p className="text-sm text-destructive mt-1 flex items-center gap-1">
                        <AlertCircle className="h-3 w-3" />
                        {errors.recipient}
                      </p>
                    )}
                  </div>
                  <div>
                    <Label htmlFor="subject">Sujet <span className="text-destructive">*</span></Label>
                    <Input
                      id="subject"
                      value={newInteraction.subject}
                      onChange={(e) => {
                        setNewInteraction({...newInteraction, subject: e.target.value});
                        setErrors({...errors, subject: ''});
                      }}
                      placeholder="Sujet de l'email"
                      className={errors.subject ? 'border-destructive' : ''}
                    />
                    {errors.subject && (
                      <p className="text-sm text-destructive mt-1 flex items-center gap-1">
                        <AlertCircle className="h-3 w-3" />
                        {errors.subject}
                      </p>
                    )}
                  </div>
                  <div>
                    <Label htmlFor="emailBody">Corps de l'email <span className="text-destructive">*</span></Label>
                    <Textarea
                      id="emailBody"
                      value={newInteraction.emailBody}
                      onChange={(e) => {
                        setNewInteraction({...newInteraction, emailBody: e.target.value});
                        setErrors({...errors, emailBody: ''});
                      }}
                      placeholder="Contenu de l'email..."
                      rows={8}
                      className={errors.emailBody ? 'border-destructive' : ''}
                    />
                    {errors.emailBody && (
                      <p className="text-sm text-destructive mt-1 flex items-center gap-1">
                        <AlertCircle className="h-3 w-3" />
                        {errors.emailBody}
                      </p>
                    )}
                  </div>
                </>
              )}

              {/* Formulaire pour Appel */}
              {newInteraction.typeCode === 'call' && (
                <>
                  <div>
                    <Label htmlFor="recipient">Avec qui <span className="text-destructive">*</span></Label>
                    <div className="grid grid-cols-2 gap-2">
                      <Select
                        value={newInteraction.withUserId || 'none'}
                        onValueChange={(value) => {
                          setNewInteraction({
                            ...newInteraction,
                            withUserId: value === 'none' ? '' : value,
                            withContactId: value !== 'none' ? '' : newInteraction.withContactId
                          });
                          setErrors({...errors, recipient: ''});
                        }}
                      >
                        <SelectTrigger>
                          <SelectValue placeholder="Utilisateur" />
                        </SelectTrigger>
                        <SelectContent>
                          <SelectItem value="none">Aucun utilisateur</SelectItem>
                          {users.map((user) => (
                            <SelectItem key={user.id} value={user.id}>
                              {user.firstName} {user.lastName} ({user.email})
                            </SelectItem>
                          ))}
                        </SelectContent>
                      </Select>
                      <Select
                        value={newInteraction.withContactId || 'none'}
                        onValueChange={(value) => {
                          setNewInteraction({
                            ...newInteraction,
                            withContactId: value === 'none' ? '' : value,
                            withUserId: value !== 'none' ? '' : newInteraction.withUserId
                          });
                          setErrors({...errors, recipient: ''});
                        }}
                      >
                        <SelectTrigger>
                          <SelectValue placeholder="Contact" />
                        </SelectTrigger>
                        <SelectContent>
                          <SelectItem value="none">Aucun contact</SelectItem>
                          {contacts.map((contact) => (
                            <SelectItem key={contact.id} value={contact.id}>
                              {contact.firstName || contact.first_name} {contact.lastName || contact.last_name} ({contact.email})
                            </SelectItem>
                          ))}
                        </SelectContent>
                      </Select>
                    </div>
                    {errors.recipient && (
                      <p className="text-sm text-destructive mt-1 flex items-center gap-1">
                        <AlertCircle className="h-3 w-3" />
                        {errors.recipient}
                      </p>
                    )}
                  </div>
                  <div>
                    <Label htmlFor="subject">Sujet (optionnel)</Label>
                    <Input
                      id="subject"
                      value={newInteraction.subject}
                      onChange={(e) => {
                        setNewInteraction({...newInteraction, subject: e.target.value});
                      }}
                      placeholder="Sujet de l'appel"
                    />
                  </div>
                  <div>
                    <Label htmlFor="callNotes">Notes de l'appel</Label>
                    <Textarea
                      id="callNotes"
                      value={newInteraction.callNotes}
                      onChange={(e) => {
                        setNewInteraction({...newInteraction, callNotes: e.target.value});
                      }}
                      placeholder="Notes sur l'appel..."
                      rows={6}
                    />
                  </div>
                </>
              )}

              {/* Formulaire pour Réunion */}
              {newInteraction.typeCode === 'meeting' && (
                <>
                  <div>
                    <Label htmlFor="meetingGroupName" className="flex items-center gap-2">
                      Nom du groupe de réunion <span className="text-destructive">*</span>
                    </Label>
                    <Input
                      id="meetingGroupName"
                      value={newInteraction.meetingGroupName}
                      onChange={(e) => {
                        setNewInteraction({...newInteraction, meetingGroupName: e.target.value});
                        setErrors({...errors, meetingGroupName: ''});
                      }}
                      placeholder="Ex: Réunion équipe commerciale"
                      className={errors.meetingGroupName ? 'border-destructive' : ''}
                    />
                    {errors.meetingGroupName && (
                      <p className="text-sm text-destructive mt-1 flex items-center gap-1">
                        <AlertCircle className="h-3 w-3" />
                        {errors.meetingGroupName}
                      </p>
                    )}
                  </div>
                  <div>
                    <Label htmlFor="subject">Sujet de la réunion</Label>
                    <Input
                      id="subject"
                      value={newInteraction.subject}
                      onChange={(e) => {
                        setNewInteraction({...newInteraction, subject: e.target.value});
                        setErrors({...errors, content: ''});
                      }}
                      placeholder="Sujet de la réunion"
                    />
                  </div>
                  <div>
                    <Label htmlFor="content">Description (optionnel)</Label>
                    <Textarea
                      id="content"
                      value={newInteraction.content}
                      onChange={(e) => {
                        setNewInteraction({...newInteraction, content: e.target.value});
                        setErrors({...errors, content: ''});
                      }}
                      placeholder="Description de la réunion..."
                      rows={4}
                      maxLength={4000}
                    />
                  </div>
                  <div>
                    <Label className="flex items-center gap-2">
                      <Users className="h-4 w-4" />
                      Participants <span className="text-destructive">*</span>
                    </Label>
                    <div className="grid grid-cols-2 gap-4 mt-2">
                      <div>
                        <Label className="text-sm text-muted-foreground mb-2 block">Utilisateurs</Label>
                        <div className="space-y-2 max-h-40 overflow-y-auto border rounded-md p-2">
                          {isLoadingContacts ? (
                            <div className="flex items-center gap-2 text-sm text-muted-foreground">
                              <Loader2 className="h-4 w-4 animate-spin" />
                              Chargement...
                            </div>
                          ) : users.length === 0 ? (
                            <div className="text-sm text-muted-foreground">Aucun utilisateur disponible</div>
                          ) : (
                            users
                              .filter((u) => u.id !== user?.id) // Exclure l'utilisateur actuel
                              .map((u) => (
                              <div key={u.id} className="flex items-center space-x-2">
                                <input
                                  type="checkbox"
                                  id={`user-${u.id}`}
                                  checked={newInteraction.selectedUserIds.includes(u.id)}
                                  onChange={(e) => {
                                    if (e.target.checked) {
                                      setNewInteraction({
                                        ...newInteraction,
                                        selectedUserIds: [...newInteraction.selectedUserIds, u.id]
                                      });
                                    } else {
                                      setNewInteraction({
                                        ...newInteraction,
                                        selectedUserIds: newInteraction.selectedUserIds.filter(id => id !== u.id)
                                      });
                                    }
                                    setErrors({...errors, participants: ''});
                                  }}
                                  className="rounded"
                                />
                                <label htmlFor={`user-${u.id}`} className="text-sm cursor-pointer">
                                  {`${u.firstName || ''} ${u.lastName || ''}`.trim() || u.email}
                                </label>
                              </div>
                            ))
                          )}
                        </div>
                      </div>
                      <div>
                        <Label className="text-sm text-muted-foreground mb-2 block">Contacts</Label>
                        <div className="space-y-2 max-h-40 overflow-y-auto border rounded-md p-2">
                          {isLoadingContacts ? (
                            <div className="flex items-center gap-2 text-sm text-muted-foreground">
                              <Loader2 className="h-4 w-4 animate-spin" />
                              Chargement...
                            </div>
                          ) : contacts.length === 0 ? (
                            <div className="text-sm text-muted-foreground">Aucun contact disponible</div>
                          ) : (
                            contacts.map((contact) => (
                              <div key={contact.id} className="flex items-center space-x-2">
                                <input
                                  type="checkbox"
                                  id={`contact-${contact.id}`}
                                  checked={newInteraction.selectedContactIds.includes(contact.id)}
                                  onChange={(e) => {
                                    if (e.target.checked) {
                                      setNewInteraction({
                                        ...newInteraction,
                                        selectedContactIds: [...newInteraction.selectedContactIds, contact.id]
                                      });
                                    } else {
                                      setNewInteraction({
                                        ...newInteraction,
                                        selectedContactIds: newInteraction.selectedContactIds.filter(id => id !== contact.id)
                                      });
                                    }
                                    setErrors({...errors, participants: ''});
                                  }}
                                  className="rounded"
                                />
                                <label htmlFor={`contact-${contact.id}`} className="text-sm cursor-pointer">
                                  {`${contact.firstName || contact.first_name || ''} ${contact.lastName || contact.last_name || ''}`.trim() || contact.email}
                                </label>
                              </div>
                            ))
                          )}
                        </div>
                      </div>
                    </div>
                    {errors.participants && (
                      <p className="text-sm text-destructive mt-1 flex items-center gap-1">
                        <AlertCircle className="h-3 w-3" />
                        {errors.participants}
                      </p>
                    )}
                    <p className="text-xs text-muted-foreground mt-1">
                      Vous serez automatiquement inclus comme organisateur. Sélectionnez au moins un autre participant pour la réunion.
                    </p>
                  </div>
                </>
              )}

              {/* Formulaire pour autres types (notification, note) */}
              {newInteraction.typeCode && 
               newInteraction.typeCode !== 'email' && 
               newInteraction.typeCode !== 'call' && 
               newInteraction.typeCode !== 'meeting' && (
                <>
                  <div>
                    <Label htmlFor="subject">Sujet (optionnel)</Label>
                    <Input
                      id="subject"
                      value={newInteraction.subject}
                      onChange={(e) => {
                        setNewInteraction({...newInteraction, subject: e.target.value});
                      }}
                      placeholder="Sujet"
                    />
                  </div>
                  <div>
                    <Label htmlFor="content" className="flex items-center gap-2">
                      Contenu <span className="text-destructive">*</span>
                    </Label>
                    <Textarea
                      id="content"
                      value={newInteraction.content}
                      onChange={(e) => {
                        setNewInteraction({...newInteraction, content: e.target.value});
                        setErrors({...errors, content: ''});
                      }}
                      placeholder="Décrivez l'interaction en détail..."
                      rows={6}
                      maxLength={4000}
                      className={errors.content ? 'border-destructive' : ''}
                    />
                    <div className="flex justify-between items-center mt-1">
                      {errors.content && (
                        <p className="text-sm text-destructive flex items-center gap-1">
                          <AlertCircle className="h-3 w-3" />
                          {errors.content}
                        </p>
                      )}
                      <p className="text-xs text-muted-foreground ml-auto">
                        {newInteraction.content.length}/4000 caractères
                      </p>
                    </div>
                  </div>
                </>
              )}

              {/* Date et heure (commun à tous les types) */}
              {newInteraction.typeCode && (
                <div>
                  <Label htmlFor="occurredAt">Date et heure</Label>
                  <Input
                    id="occurredAt"
                    type="datetime-local"
                    value={newInteraction.occurredAt}
                    onChange={(e) => {
                      setNewInteraction({...newInteraction, occurredAt: e.target.value});
                    }}
                  />
                </div>
              )}

              <div className="flex gap-2 pt-2">
                <Button 
                  variant="outline" 
                  onClick={() => {
                    setIsCreateDialogOpen(false);
                    setNewInteraction({ 
                      content: '',
                      subject: '',
                      typeCode: '', 
                      groupId: '',
                      occurredAt: new Date().toISOString().slice(0, 16),
                      toUserId: '',
                      toContactId: '',
                      emailBody: '',
                      withUserId: '',
                      withContactId: '',
                      callNotes: ''
                    });
                    setErrors({});
                  }}
                  className="flex-1"
                >
                  Annuler
                </Button>
                <Button onClick={handleCreateInteraction} className="flex-1">
                  Créer l'interaction
                </Button>
              </div>
            </div>
          </DialogContent>
        </Dialog>
      </div>

      <div className="flex gap-4 items-center">
        <div className="flex-1 relative">
          <Search className="absolute left-3 top-1/2 transform -translate-y-1/2 text-muted-foreground h-4 w-4" />
          <Input
            placeholder="Rechercher une interaction..."
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            className="pl-10"
          />
        </div>
        <Button variant="outline">
          <Filter className="h-4 w-4 mr-2" />
          Filtres
        </Button>
      </div>

      <Tabs value={activeTab} onValueChange={setActiveTab}>
        <TabsList className="grid w-full grid-cols-5">
          <TabsTrigger value="all">Toutes</TabsTrigger>
          <TabsTrigger value="call">Appels</TabsTrigger>
          <TabsTrigger value="email">Emails</TabsTrigger>
          <TabsTrigger value="notification">Notifications</TabsTrigger>
          <TabsTrigger value="meeting">Réunions</TabsTrigger>
        </TabsList>

        <TabsContent value={activeTab} className="space-y-4">
          {isLoading ? (
            <Card>
              <CardContent className="flex items-center justify-center h-32">
                <Loader2 className="h-6 w-6 animate-spin mr-2" />
                <p className="text-muted-foreground">Chargement des interactions...</p>
              </CardContent>
            </Card>
          ) : filteredInteractions.length === 0 ? (
            <Card>
              <CardContent className="flex items-center justify-center h-32">
                <p className="text-muted-foreground">Aucune interaction trouvée</p>
              </CardContent>
            </Card>
          ) : (
            filteredInteractions.map((interaction) => {
              const typeCode = getTypeCode(interaction);
              return (
              <Card key={interaction.id} className="hover:shadow-md transition-shadow">
                <CardHeader className="pb-3">
                  <div className="flex items-start justify-between gap-4">
                    <div className="flex-1 flex items-start gap-3">
                      <div className="mt-1">
                        {getInteractionIcon(typeCode)}
                      </div>
                      <div className="flex-1 space-y-1">
                        <div className="flex items-center gap-2 flex-wrap">
                          <CardTitle className="text-lg">
                            {interaction.content?.slice(0, 60) || 'Sans contenu'}
                          </CardTitle>
                          <Badge variant="outline">{getTypeLabel(typeCode)}</Badge>
                          {interaction.workflowStatus && (
                            <Badge variant="secondary" className="text-xs">
                              {interaction.workflowStatus}
                            </Badge>
                          )}
                        </div>
                        {interaction.groupName && (
                          <div className="flex items-center gap-1 text-xs text-muted-foreground">
                            <Users className="h-3 w-3" />
                            <span>{interaction.groupName}</span>
                          </div>
                        )}
                      </div>
                    </div>
                    <div className="flex gap-2">
                      {typeCode === 'meeting' && interaction.groupId && (
                        <Button 
                          variant="default" 
                          size="sm"
                          onClick={() => handleOpenMeeting(interaction)}
                        >
                          <MessageSquare className="h-4 w-4 mr-1" />
                          Ouvrir
                        </Button>
                      )}
                      {(typeCode === 'email' || typeCode === 'call') && (
                        <Button
                          variant="outline"
                          size="sm"
                          onClick={() => handleOpenDetail(interaction)}
                        >
                          <Eye className="h-4 w-4 mr-1" />
                          Détails
                        </Button>
                      )}
                      {/* Bouton supprimer visible seulement pour le créateur ou un admin */}
                      {user && (user.role === 'admin' || interaction.createdBy === user.id) && (
                        <Button
                          variant="outline"
                          size="icon"
                          className="text-destructive border-destructive/40 h-8 w-8"
                          onClick={async () => {
                            try {
                              await api.delete(`/interactions/${interaction.id}`);
                              await loadInteractions();
                              toast({
                                title: 'Interaction supprimée',
                                description: 'L\'interaction a été supprimée avec succès.'
                              });
                            } catch (error: any) {
                              const message = error?.response?.data?.message || error?.message || 'Impossible de supprimer l\'interaction';
                              toast({
                                title: 'Erreur',
                                description: message,
                                variant: 'destructive'
                              });
                            }
                          }}
                          aria-label="Supprimer l'interaction"
                        >
                          <Trash2 className="h-4 w-4" />
                        </Button>
                      )}
                    </div>
                  </div>
                </CardHeader>
                <CardContent>
                  <div className="space-y-3">
                    {interaction.content && (
                      <p className="text-sm text-muted-foreground whitespace-pre-wrap">
                        {interaction.content}
                      </p>
                    )}
                    {!interaction.content && (
                      <p className="text-sm text-muted-foreground italic">Aucun contenu</p>
                    )}
                    <div className="flex flex-wrap justify-between items-center gap-2 text-xs text-muted-foreground pt-2 border-t">
                      <div className="flex flex-col gap-1">
                        <span>
                          Créé par: <strong>{interaction.creatorFirstName} {interaction.creatorLastName}</strong>
                        </span>
                        {interaction.createdAt && (
                          <span>
                            Créé le: {new Date(interaction.createdAt).toLocaleString('fr-FR', {
                              day: '2-digit',
                              month: '2-digit',
                              year: 'numeric',
                              hour: '2-digit',
                              minute: '2-digit'
                            })}
                          </span>
                        )}
                        {interaction.updatedAt && interaction.updatedAt !== interaction.createdAt && (
                          <span className="text-xs">
                            Modifié le: {new Date(interaction.updatedAt).toLocaleString('fr-FR', {
                              day: '2-digit',
                              month: '2-digit',
                              year: 'numeric',
                              hour: '2-digit',
                              minute: '2-digit'
                            })}
                          </span>
                        )}
                      </div>
                    </div>
                  </div>
                </CardContent>
              </Card>
              );
            })
          )}
        </TabsContent>
      </Tabs>

      {/* Meeting Thread Dialog */}
      <Dialog open={showMeetingThread} onOpenChange={setShowMeetingThread}>
        <DialogContent className="max-w-4xl h-[80vh] flex flex-col">
          <DialogHeader>
            <DialogTitle>Discussion de réunion</DialogTitle>
            <DialogDescription>
              Messages et échanges liés à cette interaction
            </DialogDescription>
          </DialogHeader>
          <div className="flex-1 overflow-hidden">
            {selectedMeetingId && (
              <MessageThread 
                interactionId={selectedMeetingId}
                canControlMeeting={!!user && (user.role === 'admin' || (!!selectedMeetingCreatorId && selectedMeetingCreatorId === user.id))}
                initialEnded={selectedMeetingStatus === 'ended'}
              />
            )}
          </div>
        </DialogContent>
      </Dialog>

      <Dialog
        open={isDetailDialogOpen}
        onOpenChange={(open) => {
          setIsDetailDialogOpen(open);
          if (!open) {
            setSelectedInteractionForDetail(null);
            setDetailEmailBody('');
          }
        }}
      >
        <DialogContent className="max-w-xl max-h-[80vh] overflow-y-auto">
          <DialogHeader>
            <DialogTitle>Détails de l'interaction</DialogTitle>
            <DialogDescription>
              Informations complètes sur l'appel ou l'email sélectionné
            </DialogDescription>
          </DialogHeader>
          {selectedInteractionForDetail && (
            <div className="space-y-4">
              <div className="flex items-center gap-2">
                {getInteractionIcon(getTypeCode(selectedInteractionForDetail))}
                <Badge variant="outline">
                  {getTypeLabel(getTypeCode(selectedInteractionForDetail))}
                </Badge>
              </div>
              <div className="space-y-1">
                <div className="text-sm text-muted-foreground">
                  Créé par {selectedInteractionForDetail.creatorFirstName} {selectedInteractionForDetail.creatorLastName}
                </div>
                {selectedInteractionForDetail.createdAt && (
                  <div className="text-xs text-muted-foreground">
                    Créé le {' '}
                    {new Date(selectedInteractionForDetail.createdAt).toLocaleString('fr-FR', {
                      day: '2-digit',
                      month: '2-digit',
                      year: 'numeric',
                      hour: '2-digit',
                      minute: '2-digit'
                    })}
                  </div>
                )}
              </div>
              <div className="space-y-2">
                <div className="font-semibold">Sujet</div>
                <div className="text-sm">
                  {selectedInteractionForDetail.content || 'Sans sujet'}
                </div>
              </div>
              {getTypeCode(selectedInteractionForDetail) === 'email' && (
                <div className="space-y-2">
                  <div className="font-semibold">Contenu de l'email</div>
                  <div className="text-sm whitespace-pre-wrap break-words border rounded-md p-3 bg-muted/40">
                    {detailEmailBody || selectedInteractionForDetail.content || "Aucun contenu"}
                  </div>
                </div>
              )}
              {getTypeCode(selectedInteractionForDetail) === 'call' && (
                <div className="space-y-2">
                  <div className="font-semibold">Notes de l'appel</div>
                  <div className="text-sm whitespace-pre-wrap break-words border rounded-md p-3 bg-muted/40">
                    {selectedInteractionForDetail.content || "Aucune note"}
                  </div>
                </div>
              )}
            </div>
          )}
        </DialogContent>
      </Dialog>
    </div>
  );
}