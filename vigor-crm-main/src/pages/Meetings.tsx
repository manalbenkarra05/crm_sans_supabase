import React, { useState, useEffect, useCallback } from 'react';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { MessageThread } from '@/components/MessageThread';
import { Calendar, Users, MessageSquare, Loader2, UserPlus, XCircle } from 'lucide-react';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogTrigger, DialogDescription } from '@/components/ui/dialog';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Label } from '@/components/ui/label';
import { useToast } from '@/hooks/use-toast';
import { useAuth } from '@/contexts/AuthContext';
import api from '@/lib/api';

interface Meeting {
  id: string;
  title: string;
  groupId?: string;
  createdAt?: string;
  workflowStatus?: string;
}

interface InteractionDetails {
  id: string;
  participants?: Array<{
    userId: string;
    participantRole: string;
  }>;
  workflowStatus?: string;
}

type MeetingApiResponse = {
  id: string;
  content?: string;
  groupId?: string;
  createdAt?: string;
};

type GroupApiResponse = {
  id: string;
  name?: string;
};

export default function Meetings() {
  const [meetings, setMeetings] = useState<Meeting[]>([]);
  const [selectedMeeting, setSelectedMeeting] = useState<Meeting | null>(null);
  const [groupNames, setGroupNames] = useState<Record<string, string>>({});
  const [isLoading, setIsLoading] = useState(true);
  const [isAddMemberDialogOpen, setIsAddMemberDialogOpen] = useState(false);
  const [contacts, setContacts] = useState<any[]>([]);
  const [selectedContactId, setSelectedContactId] = useState<string>('');
  const [isLoadingContacts, setIsLoadingContacts] = useState(false);
  const [interactionDetails, setInteractionDetails] = useState<InteractionDetails | null>(null);
  const [isEndingMeeting, setIsEndingMeeting] = useState(false);
  const { toast } = useToast();
  const { user } = useAuth();

  const loadMeetings = useCallback(async () => {
    try {
      setIsLoading(true);
      const [interactionsResponse, groupsResponse] = await Promise.all([
        api.get('/interactions', { params: { type: 'meeting', pageSize: 100 } }),
        api.get('/groups', { params: { pageSize: 200 } })
      ]);

      const interactionItems = Array.isArray(interactionsResponse.data)
        ? interactionsResponse.data
        : interactionsResponse.data?.items ?? [];

      const normalizedMeetings: Meeting[] = (interactionItems as MeetingApiResponse[]).map((interaction) => ({
        id: interaction.id,
        title: interaction.content || 'Réunion',
        groupId: interaction.groupId,
        createdAt: interaction.createdAt
      }));

      setMeetings(normalizedMeetings);
      if (normalizedMeetings.length > 0) {
        setSelectedMeeting(normalizedMeetings[0]);
      }

      const groupItems = Array.isArray(groupsResponse.data)
        ? groupsResponse.data
        : groupsResponse.data?.items ?? [];

      const lookup: Record<string, string> = {};
      (groupItems as GroupApiResponse[]).forEach((group) => {
        lookup[group.id] = group.name ?? 'Groupe';
      });
      setGroupNames(lookup);
    } catch (error) {
      console.error('Error loading meetings:', error);
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    loadMeetings();
  }, [loadMeetings]);

  const handleSelectMeeting = async (meeting: Meeting) => {
    setSelectedMeeting(meeting);
    // Charger les détails de l'interaction pour vérifier si l'utilisateur est l'organisateur
    try {
      const response = await api.get(`/interactions/${meeting.id}`);
      setInteractionDetails(response.data);
    } catch (error) {
      console.error('Error loading interaction details:', error);
      setInteractionDetails(null);
    }
  };

  const handleEndMeeting = async () => {
    if (!selectedMeeting?.id) return;

    try {
      setIsEndingMeeting(true);
      await api.post(`/employee/interactions/meetings/interactions/${selectedMeeting.id}/end`);
      toast({
        title: "Réunion terminée",
        description: "La réunion a été terminée avec succès"
      });
      // Recharger les détails de l'interaction
      if (selectedMeeting.id) {
        const response = await api.get(`/interactions/${selectedMeeting.id}`);
        setInteractionDetails(response.data);
      }
      // Recharger la liste des réunions
      loadMeetings();
    } catch (error: any) {
      const errorMessage = error?.response?.data?.message || error?.message || "Impossible de terminer la réunion";
      toast({
        title: "Erreur",
        description: errorMessage,
        variant: "destructive"
      });
    } finally {
      setIsEndingMeeting(false);
    }
  };

  const isOrganizer = interactionDetails?.participants?.some(
    p => p.userId === user?.id && p.participantRole === 'organizer'
  ) ?? false;
  const isMeetingEnded = interactionDetails?.workflowStatus === 'ended';

  const loadContacts = useCallback(async () => {
    try {
      setIsLoadingContacts(true);
      const response = await api.get('/contacts', { params: { pageSize: 200, active: true } });
      const payload = Array.isArray(response.data)
        ? response.data
        : response.data?.items ?? [];
      setContacts(payload);
    } catch (error) {
      console.error('Error loading contacts:', error);
      toast({
        title: "Erreur",
        description: "Impossible de charger les contacts",
        variant: "destructive"
      });
    } finally {
      setIsLoadingContacts(false);
    }
  }, [toast]);

  const handleAddMember = async () => {
    if (!selectedMeeting?.groupId || !selectedContactId) {
      toast({
        title: "Erreur",
        description: "Veuillez sélectionner un contact",
        variant: "destructive"
      });
      return;
    }

    try {
      // Le backend gère automatiquement la conversion contact -> user
      await api.post(`/employee/interactions/meetings/groups/${selectedMeeting.groupId}/members`, {
        contactId: selectedContactId
      });

      toast({
        title: "Membre ajouté",
        description: "Le membre a été ajouté au groupe avec succès"
      });
      setSelectedContactId('');
      setIsAddMemberDialogOpen(false);
    } catch (error: any) {
      const errorMessage = error?.response?.data?.message || error?.message || "Impossible d'ajouter le membre";
      toast({
        title: "Erreur",
        description: errorMessage,
        variant: "destructive"
      });
    }
  };

  if (isLoading) {
    return (
      <div className="flex items-center justify-center h-96">
        <div className="text-center space-y-4">
          <Loader2 className="h-12 w-12 animate-spin mx-auto text-primary" />
          <p className="text-muted-foreground">Chargement des réunions...</p>
        </div>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-3xl font-bold">Réunions</h1>
        <p className="text-muted-foreground">Gérez vos réunions et discussions d'équipe</p>
      </div>

      <div className="grid gap-6 md:grid-cols-3">
        {/* Meetings List */}
        <Card className="md:col-span-1">
          <CardHeader>
            <CardTitle className="flex items-center gap-2">
              <Calendar className="h-5 w-5" />
              Réunions récentes
            </CardTitle>
          </CardHeader>
          <CardContent className="space-y-2">
            {meetings.length === 0 ? (
              <p className="text-sm text-muted-foreground text-center py-8">
                Aucune réunion disponible
              </p>
            ) : (
              meetings.map((meeting) => (
                <Card
                  key={meeting.id}
                  className={`cursor-pointer transition-colors ${
                    selectedMeeting?.id === meeting.id ? 'bg-primary/10 border-primary' : ''
                  }`}
                  onClick={() => handleSelectMeeting(meeting)}
                >
                  <CardContent className="p-3">
                    <h4 className="font-semibold text-sm mb-1">{meeting.title}</h4>
                    <div className="flex items-center gap-2 text-xs text-muted-foreground">
                      <Users className="h-3 w-3" />
                      {meeting.groupId ? groupNames[meeting.groupId] ?? 'Groupe' : 'Groupe'}
                    </div>
                    <p className="text-xs text-muted-foreground mt-1">
                      {meeting.createdAt ? new Date(meeting.createdAt).toLocaleDateString('fr-FR') : ''}
                    </p>
                  </CardContent>
                </Card>
              ))
            )}
          </CardContent>
        </Card>

        {/* Meeting Details and Messages */}
        <Card className="md:col-span-2">
          {selectedMeeting ? (
            <>
              <CardHeader>
                <div className="flex items-start justify-between">
                  <div className="flex-1">
                    <CardTitle className="flex items-center gap-2">
                      <MessageSquare className="h-5 w-5" />
                      {selectedMeeting.title}
                    </CardTitle>
                    <p className="text-sm text-muted-foreground">
                      {selectedMeeting.groupId ? groupNames[selectedMeeting.groupId] ?? 'Groupe' : 'Groupe'} • {' '}
                      {selectedMeeting.createdAt
                        ? new Date(selectedMeeting.createdAt).toLocaleDateString('fr-FR', {
                            day: 'numeric',
                            month: 'long',
                            year: 'numeric'
                          })
                        : ''}
                    </p>
                  </div>
                  <div className="flex gap-2">
                    {isOrganizer && !isMeetingEnded && (
                      <Button 
                        variant="destructive" 
                        size="sm"
                        onClick={handleEndMeeting}
                        disabled={isEndingMeeting}
                      >
                        {isEndingMeeting ? (
                          <>
                            <Loader2 className="h-4 w-4 mr-2 animate-spin" />
                            Arrêt...
                          </>
                        ) : (
                          <>
                            <XCircle className="h-4 w-4 mr-2" />
                            Arrêter la réunion
                          </>
                        )}
                      </Button>
                    )}
                    {isMeetingEnded && (
                      <Badge variant="secondary" className="mr-2">
                        Réunion terminée
                      </Badge>
                    )}
                    {selectedMeeting.groupId && (
                      <Dialog open={isAddMemberDialogOpen} onOpenChange={setIsAddMemberDialogOpen}>
                      <DialogTrigger asChild>
                        <Button 
                          variant="outline" 
                          size="sm"
                          onClick={() => {
                            loadContacts();
                          }}
                        >
                          <UserPlus className="h-4 w-4 mr-2" />
                          Ajouter un membre
                        </Button>
                      </DialogTrigger>
                      <DialogContent>
                        <DialogHeader>
                          <DialogTitle>Ajouter un membre au groupe</DialogTitle>
                          <DialogDescription>
                            Sélectionnez un contact à ajouter au groupe de réunion
                          </DialogDescription>
                        </DialogHeader>
                        <div className="space-y-4 py-4">
                          <div>
                            <Label htmlFor="contact">Contact</Label>
                            {isLoadingContacts ? (
                              <div className="flex items-center gap-2 text-sm text-muted-foreground mt-2">
                                <Loader2 className="h-4 w-4 animate-spin" />
                                Chargement des contacts...
                              </div>
                            ) : (
                              <Select
                                value={selectedContactId}
                                onValueChange={setSelectedContactId}
                              >
                                <SelectTrigger className="mt-2">
                                  <SelectValue placeholder="Sélectionner un contact" />
                                </SelectTrigger>
                                <SelectContent>
                                  {contacts.map((contact) => (
                                    <SelectItem key={contact.id} value={contact.id}>
                                      {contact.firstName || contact.first_name} {contact.lastName || contact.last_name} ({contact.email})
                                    </SelectItem>
                                  ))}
                                </SelectContent>
                              </Select>
                            )}
                          </div>
                          <div className="flex gap-2 justify-end">
                            <Button 
                              variant="outline" 
                              onClick={() => {
                                setIsAddMemberDialogOpen(false);
                                setSelectedContactId('');
                              }}
                            >
                              Annuler
                            </Button>
                            <Button onClick={handleAddMember}>
                              Ajouter
                            </Button>
                          </div>
                        </div>
                      </DialogContent>
                    </Dialog>
                    )}
                  </div>
                </div>
              </CardHeader>
              <CardContent className="h-[600px] flex flex-col p-0 overflow-hidden">
                <MessageThread interactionId={selectedMeeting.id} />
              </CardContent>
            </>
          ) : (
            <CardContent className="flex items-center justify-center h-[600px]">
              <p className="text-muted-foreground">
                Sélectionnez une réunion pour voir les messages
              </p>
            </CardContent>
          )}
        </Card>
      </div>
    </div>
  );
}
