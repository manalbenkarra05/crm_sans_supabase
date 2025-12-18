import React, { useState, useEffect } from 'react';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Textarea } from '@/components/ui/textarea';
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogTrigger } from '@/components/ui/dialog';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Badge } from '@/components/ui/badge';
import { Bell, Calendar, Plus, Search, Trash2, Clock, AlertCircle } from 'lucide-react';
import { useToast } from '@/hooks/use-toast';
import api from '@/lib/api';
import { useAuth } from '@/contexts/AuthContext';

interface Reminder {
  id: string;
  title: string;
  description: string | null;
  reminder_date: string;
  reminder_time: string;
  status: 'pending' | 'completed' | 'cancelled';
  priority: 'low' | 'medium' | 'high';
  created_by: string;
  created_at: string;
  interaction_id?: string;
  notified?: boolean;
}

interface BackendReminder {
  id: string;
  title: string;
  description: string | null;
  createdBy: string;
  assignedTo: string;
  relatedUserId?: string | null;
  relatedGroupId?: string | null;
  relatedInteractionId?: string | null;
  dueAt: string;
  status: string;
  createdAt: string;
  updatedAt: string;
}

const priorityConfig = {
  low: { label: 'Basse', color: 'bg-gray-100 text-gray-800' },
  medium: { label: 'Moyenne', color: 'bg-yellow-100 text-yellow-800' },
  high: { label: 'Haute', color: 'bg-red-100 text-red-800' }
};

const statusConfig = {
  pending: { label: 'En attente', color: 'bg-blue-100 text-blue-800' },
  completed: { label: 'Terminé', color: 'bg-green-100 text-green-800' },
  cancelled: { label: 'Annulé', color: 'bg-gray-100 text-gray-800' }
};

export default function Reminders() {
  const [reminders, setReminders] = useState<Reminder[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [searchTerm, setSearchTerm] = useState('');
  const [filterStatus, setFilterStatus] = useState('all');
  const [isCreateDialogOpen, setIsCreateDialogOpen] = useState(false);
  const [newReminder, setNewReminder] = useState({
    title: '',
    description: '',
    reminder_date: '',
    reminder_time: '',
    priority: 'medium' as const
  });
  const { toast } = useToast();
  const { user } = useAuth();

  useEffect(() => {
    loadReminders();
  }, []);

  // Check for due reminders every minute
  useEffect(() => {
    const checkDueReminders = () => {
      const now = new Date();
      const today = now.toISOString().split('T')[0];
      const currentTime = now.toTimeString().slice(0, 5);

      reminders.forEach(async (reminder) => {
        if (
          reminder.status === 'pending' &&
          !reminder.notified &&
          reminder.reminder_date === today &&
          reminder.reminder_time <= currentTime
        ) {
          // Show notification
          toast({
            title: "⏰ Rappel!",
            description: reminder.title,
            duration: 10000,
          });

          // Mark as notified
          await api.put(`/reminders/${reminder.id}/notify`, { notified: true });
        }
      });
    };

    const interval = setInterval(checkDueReminders, 60000); // Check every minute
    checkDueReminders(); // Check immediately

    return () => clearInterval(interval);
  }, [reminders, toast]);

  const loadReminders = async () => {
    try {
      setIsLoading(true);
      const res = await api.get<BackendReminder[]>('/reminders');
      const data = res.data || [];

      const mapped: Reminder[] = data.map((r) => {
        const due = r.dueAt ? new Date(r.dueAt) : new Date();
        const iso = due.toISOString();
        const [datePart, timePart] = iso.split('T');
        const time = timePart?.slice(0, 5) ?? '00:00';

        let status: Reminder['status'];
        switch (r.status) {
          case 'done':
          case 'completed':
            status = 'completed';
            break;
          case 'canceled':
          case 'cancelled':
            status = 'cancelled';
            break;
          default:
            status = 'pending';
            break;
        }

        const priority: Reminder['priority'] = 'medium';

        return {
          id: r.id,
          title: r.title,
          description: r.description,
          reminder_date: datePart,
          reminder_time: time,
          status,
          priority,
          created_by: r.createdBy,
          created_at: r.createdAt,
          interaction_id: r.relatedInteractionId ?? undefined,
          notified: false,
        };
      });

      setReminders(mapped);
    } catch (error) {
      console.error('Error loading reminders:', error);
      toast({
        title: "Erreur",
        description: "Impossible de charger les rappels",
        variant: "destructive"
      });
    } finally {
      setIsLoading(false);
    }
  };

  const handleCreateReminder = async () => {
    if (!newReminder.title || !newReminder.reminder_date || !newReminder.reminder_time) {
      toast({
        title: "Erreur",
        description: "Veuillez remplir tous les champs obligatoires",
        variant: "destructive"
      });
      return;
    }

    try {
      const dueAt = new Date(`${newReminder.reminder_date}T${newReminder.reminder_time}:00Z`).toISOString();

      await api.post('/reminders', {
        title: newReminder.title,
        description: newReminder.description || null,
        assignedTo: user?.id,
        dueAt,
        relatedUserId: null,
        relatedGroupId: null,
        relatedInteractionId: null,
      });

      setNewReminder({
        title: '',
        description: '',
        reminder_date: '',
        reminder_time: '',
        priority: 'medium'
      });
      setIsCreateDialogOpen(false);

      toast({
        title: "Rappel créé",
        description: "Le nouveau rappel a été ajouté avec succès."
      });

      await loadReminders();
    } catch (error) {
      console.error('Error creating reminder:', error);
      toast({
        title: "Erreur",
        description: "Impossible de créer le rappel",
        variant: "destructive"
      });
    }
  };

  const handleCompleteReminder = async (id: string) => {
    try {
      await api.patch(`/reminders/${id}/status`, { status: 'done' });

      toast({
        title: "Rappel marqué comme terminé"
      });

      await loadReminders();
    } catch (error) {
      console.error('Error completing reminder:', error);
      toast({
        title: "Erreur",
        description: "Impossible de mettre à jour le rappel",
        variant: "destructive"
      });
    }
  };

  const handleDeleteReminder = async (id: string) => {
    try {
      await api.delete(`/reminders/${id}`);

      toast({
        title: "Rappel supprimé"
      });

      await loadReminders();
    } catch (error) {
      console.error('Error deleting reminder:', error);
      toast({
        title: "Erreur",
        description: "Impossible de supprimer le rappel",
        variant: "destructive"
      });
    }
  };

  const filteredReminders = reminders.filter(reminder => {
    const matchesSearch = reminder.title.toLowerCase().includes(searchTerm.toLowerCase());
    const matchesStatus = filterStatus === 'all' || reminder.status === filterStatus;
    return matchesSearch && matchesStatus;
  });

  const upcomingReminders = reminders.filter(r => r.status === 'pending').length;
  const todayReminders = reminders.filter(r => {
    if (r.status !== 'pending') return false;
    const today = new Date().toISOString().split('T')[0];
    return r.reminder_date === today;
  }).length;

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <div>
          <h1 className="text-3xl font-bold text-foreground">Rappels</h1>
          <p className="text-muted-foreground">Planifiez et gérez vos rappels</p>
        </div>
        <Dialog open={isCreateDialogOpen} onOpenChange={setIsCreateDialogOpen}>
          <DialogTrigger asChild>
            <Button className="bg-primary hover:bg-primary/90">
              <Plus className="h-4 w-4 mr-2" />
              Nouveau rappel
            </Button>
          </DialogTrigger>
          <DialogContent>
            <DialogHeader>
              <DialogTitle>Créer un nouveau rappel</DialogTitle>
            </DialogHeader>
            <div className="space-y-4">
              <div>
                <Label htmlFor="title">Titre *</Label>
                <Input
                  id="title"
                  value={newReminder.title}
                  onChange={(e) => setNewReminder({...newReminder, title: e.target.value})}
                  placeholder="Titre du rappel"
                />
              </div>
              <div>
                <Label htmlFor="description">Description</Label>
                <Textarea
                  id="description"
                  value={newReminder.description}
                  onChange={(e) => setNewReminder({...newReminder, description: e.target.value})}
                  placeholder="Description (optionnel)"
                />
              </div>
              <div className="grid grid-cols-2 gap-4">
                <div>
                  <Label htmlFor="date">Date *</Label>
                  <Input
                    id="date"
                    type="date"
                    value={newReminder.reminder_date}
                    onChange={(e) => setNewReminder({...newReminder, reminder_date: e.target.value})}
                  />
                </div>
                <div>
                  <Label htmlFor="time">Heure *</Label>
                  <Input
                    id="time"
                    type="time"
                    value={newReminder.reminder_time}
                    onChange={(e) => setNewReminder({...newReminder, reminder_time: e.target.value})}
                  />
                </div>
              </div>
              <div>
                <Label htmlFor="priority">Priorité</Label>
                <Select
                  value={newReminder.priority}
                  onValueChange={(value) => setNewReminder({...newReminder, priority: value as any})}
                >
                  <SelectTrigger>
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="low">Basse</SelectItem>
                    <SelectItem value="medium">Moyenne</SelectItem>
                    <SelectItem value="high">Haute</SelectItem>
                  </SelectContent>
                </Select>
              </div>
              <Button onClick={handleCreateReminder} className="w-full">
                Créer le rappel
              </Button>
            </div>
          </DialogContent>
        </Dialog>
      </div>

      {/* Statistics */}
      <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
        <Card>
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Rappels à venir</CardTitle>
            <Bell className="h-4 w-4 text-muted-foreground" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">{upcomingReminders}</div>
          </CardContent>
        </Card>
        
        <Card>
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Aujourd'hui</CardTitle>
            <AlertCircle className="h-4 w-4 text-orange-500" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold text-orange-500">{todayReminders}</div>
          </CardContent>
        </Card>
        
        <Card>
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Total</CardTitle>
            <Calendar className="h-4 w-4 text-muted-foreground" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">{reminders.length}</div>
          </CardContent>
        </Card>
      </div>

      {/* Filters */}
      <div className="flex gap-4 items-center">
        <div className="flex-1 relative">
          <Search className="absolute left-3 top-1/2 transform -translate-y-1/2 text-muted-foreground h-4 w-4" />
          <Input
            placeholder="Rechercher un rappel..."
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            className="pl-10"
          />
        </div>
        <Select value={filterStatus} onValueChange={setFilterStatus}>
          <SelectTrigger className="w-48">
            <SelectValue placeholder="Filtrer par statut" />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value="all">Tous les statuts</SelectItem>
            <SelectItem value="pending">En attente</SelectItem>
            <SelectItem value="completed">Terminé</SelectItem>
            <SelectItem value="cancelled">Annulé</SelectItem>
          </SelectContent>
        </Select>
      </div>

      {/* Reminders List */}
      <div className="space-y-4">
        {isLoading ? (
          <Card>
            <CardContent className="flex items-center justify-center h-32">
              <div className="animate-pulse text-muted-foreground">Chargement...</div>
            </CardContent>
          </Card>
        ) : filteredReminders.length === 0 ? (
          <Card>
            <CardContent className="flex flex-col items-center justify-center h-32 text-center">
              <Bell className="h-12 w-12 text-muted-foreground mb-2" />
              <p className="text-muted-foreground">Aucun rappel trouvé</p>
              <p className="text-sm text-muted-foreground">Créez votre premier rappel pour commencer</p>
            </CardContent>
          </Card>
        ) : (
          filteredReminders.map((reminder) => (
            <Card key={reminder.id} className="hover:shadow-md transition-shadow">
              <CardContent className="p-6">
                <div className="flex items-start justify-between">
                  <div className="flex-1">
                    <div className="flex items-center gap-3 mb-2">
                      <Clock className="h-5 w-5 text-primary" />
                      <h3 className="text-xl font-semibold text-foreground">{reminder.title}</h3>
                      {(() => {
                        const cfg = statusConfig[reminder.status] ?? statusConfig['pending'];
                        return (
                          <Badge className={cfg.color}>
                            {cfg.label}
                          </Badge>
                        );
                      })()}
                      {(() => {
                        const cfg = priorityConfig[reminder.priority] ?? priorityConfig['medium'];
                        return (
                          <Badge className={cfg.color}>
                            {cfg.label}
                          </Badge>
                        );
                      })()}
                    </div>
                    {reminder.description && (
                      <p className="text-muted-foreground mb-3">{reminder.description}</p>
                    )}
                    <div className="flex gap-4 text-sm text-muted-foreground">
                      <div className="flex items-center gap-1">
                        <Calendar className="h-4 w-4" />
                        {new Date(reminder.reminder_date).toLocaleDateString('fr-FR')}
                      </div>
                      <div className="flex items-center gap-1">
                        <Clock className="h-4 w-4" />
                        {reminder.reminder_time}
                      </div>
                    </div>
                  </div>
                  <div className="flex gap-2 ml-4">
                    {reminder.status === 'pending' && (
                      <Button 
                        variant="outline" 
                        size="sm"
                        onClick={() => handleCompleteReminder(reminder.id)}
                      >
                        <Bell className="h-4 w-4 mr-1" />
                        Marquer terminé
                      </Button>
                    )}
                    <Button 
                      variant="outline" 
                      size="sm"
                      onClick={() => handleDeleteReminder(reminder.id)}
                    >
                      <Trash2 className="h-4 w-4" />
                    </Button>
                  </div>
                </div>
              </CardContent>
            </Card>
          ))
        )}
      </div>
    </div>
  );
}