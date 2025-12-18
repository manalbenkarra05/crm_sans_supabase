import React, { useState, useEffect } from 'react';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Input } from '@/components/ui/input';
import { Textarea } from '@/components/ui/textarea';
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogTrigger } from '@/components/ui/dialog';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Progress } from '@/components/ui/progress';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { TrendingUp, Euro, Calendar, User, Plus, Search, Filter, Edit, Trash2, Loader2 } from 'lucide-react';
import { useToast } from '@/hooks/use-toast';
import { opportunitiesService, contactsService, type Opportunity, type Contact } from '@/services/crmService';

const stageConfig: Record<string, { label: string; color: string }> = {
  todo: { label: 'À faire', color: 'bg-gray-100 text-gray-800' },
  in_progress: { label: 'En cours', color: 'bg-blue-100 text-blue-800' },
  done: { label: 'Terminé', color: 'bg-green-100 text-green-800' },
  cancelled: { label: 'Annulé', color: 'bg-red-100 text-red-800' }
};

const priorityConfig = {
  low: { label: 'Basse', color: 'bg-gray-100 text-gray-800' },
  medium: { label: 'Moyenne', color: 'bg-yellow-100 text-yellow-800' },
  high: { label: 'Haute', color: 'bg-red-100 text-red-800' }
};

export default function Opportunities() {
  const [opportunities, setOpportunities] = useState<Opportunity[]>([]);
  const [contacts, setContacts] = useState<Contact[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [searchTerm, setSearchTerm] = useState('');
  const [filterStage, setFilterStage] = useState('all');
  const [isCreateDialogOpen, setIsCreateDialogOpen] = useState(false);
  const [isEditDialogOpen, setIsEditDialogOpen] = useState(false);
  const [editingOpportunity, setEditingOpportunity] = useState<Opportunity | null>(null);
  const [newOpportunity, setNewOpportunity] = useState({
    title: '',
    description: '',
    status: 'todo' as const,
    priority: 'medium' as const,
    due_date: '',
    assignee_id: undefined as string | undefined
  });
  const [editOpportunity, setEditOpportunity] = useState({
    title: '',
    description: '',
    status: 'todo' as const,
    priority: 'medium' as const,
    due_date: '',
    assignee_id: '' as string | undefined
  });
  const selectableContacts = contacts.filter((contact) => contact.id && contact.id.trim().length > 0);

  const { toast } = useToast();

  useEffect(() => {
    loadOpportunities();
    loadContacts();
  }, []);

  const loadOpportunities = async () => {
    try {
      const data = await opportunitiesService.getAll();
      setOpportunities(Array.isArray(data) ? data : []);
    } catch (error) {
      console.error('Error loading opportunities:', error);
      setOpportunities([]);
      toast({
        title: "Erreur",
        description: "Impossible de charger les opportunités",
        variant: "destructive"
      });
    } finally {
      setIsLoading(false);
    }
  };

  const loadContacts = async () => {
    try {
      const data = await contactsService.getAll();
      setContacts(Array.isArray(data) ? data : []);
    } catch (error) {
      console.error('Error loading contacts:', error);
      toast({
        title: "Erreur",
        description: "Impossible de charger les contacts",
        variant: "destructive"
      });
    }
  };

  const filteredOpportunities = Array.isArray(opportunities) ? opportunities.filter(opp => {
    const matchesSearch = opp.title.toLowerCase().includes(searchTerm.toLowerCase()) ||
                         (opp.description || '').toLowerCase().includes(searchTerm.toLowerCase());
    const matchesStage = filterStage === 'all' || opp.status === filterStage;
    return matchesSearch && matchesStage;
  }) : [];

  const totalOpportunities = Array.isArray(opportunities) ? opportunities.length : 0;
  const completedOpportunities = Array.isArray(opportunities) ? opportunities.filter(opp => opp.status === 'done' || opp.status === 'completed').length : 0;
  const inProgressOpportunities = Array.isArray(opportunities) ? opportunities.filter(opp => opp.status === 'in_progress').length : 0;
  const todoOpportunities = Array.isArray(opportunities) ? opportunities.filter(opp => opp.status === 'todo').length : 0;

  const handleCreateOpportunity = async () => {
    if (!newOpportunity.assignee_id) {
      toast({
        title: "Assignation requise",
        description: "Veuillez sélectionner un contact assigné.",
        variant: "destructive"
      });
      return;
    }
    try {
      await opportunitiesService.create({
        title: newOpportunity.title,
        description: newOpportunity.description,
        status: newOpportunity.status,
        priority: newOpportunity.priority,
        due_date: newOpportunity.due_date || undefined,
        assignee_id: newOpportunity.assignee_id
      });

      setNewOpportunity({
        title: '',
        description: '',
        status: 'todo',
        priority: 'medium',
        due_date: '',
        assignee_id: undefined
      });
      setIsCreateDialogOpen(false);
      await loadOpportunities();

      toast({
        title: "Opportunité créée",
        description: "La nouvelle opportunité a été ajoutée avec succès."
      });
    } catch (error) {
      toast({
        title: "Erreur",
        description: "Impossible de créer l'opportunité",
        variant: "destructive"
      });
    }
  };

  const openEditDialog = (opportunity: Opportunity) => {
    setEditingOpportunity(opportunity);
    setEditOpportunity({
      title: opportunity.title,
      description: opportunity.description || '',
      status: (opportunity.status as 'todo' | 'in_progress' | 'done' | 'cancelled') || 'todo',
      priority: (opportunity.priority as 'low' | 'medium' | 'high') || 'medium',
      due_date: opportunity.due_date ? opportunity.due_date.substring(0, 10) : '',
      assignee_id: opportunity.assignee_id
    });
    setIsEditDialogOpen(true);
  };

  const handleUpdateOpportunity = async () => {
    if (!editingOpportunity) return;
    try {
      await opportunitiesService.update(editingOpportunity.id, {
        title: editOpportunity.title,
        description: editOpportunity.description,
        status: editOpportunity.status,
        priority: editOpportunity.priority,
        due_date: editOpportunity.due_date || undefined,
        assignee_id: editOpportunity.assignee_id
      });

      setIsEditDialogOpen(false);
      setEditingOpportunity(null);
      await loadOpportunities();

      toast({
        title: "Opportunité mise à jour",
        description: "Les modifications ont été enregistrées."
      });
    } catch (error) {
      toast({
        title: "Erreur",
        description: "Impossible de modifier l'opportunité",
        variant: "destructive"
      });
    }
  };

  const handleDeleteOpportunity = async (opportunity: Opportunity) => {
    const confirmed = window.confirm(`Supprimer l'opportunité "${opportunity.title}" ?`);
    if (!confirmed) return;

    try {
      await opportunitiesService.delete(opportunity.id);
      await loadOpportunities();
      toast({
        title: "Opportunité supprimée",
        description: "L'opportunité a été supprimée avec succès."
      });
    } catch (error) {
      toast({
        title: "Erreur",
        description: "Impossible de supprimer l'opportunité",
        variant: "destructive"
      });
    }
  };

  const formatCurrency = (amount: number) => {
    return new Intl.NumberFormat('fr-FR', {
      style: 'currency',
      currency: 'EUR'
    }).format(amount);
  };

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <div>
          <h1 className="text-3xl font-bold text-foreground">Opportunités</h1>
          <p className="text-muted-foreground">Gérez votre pipeline commercial</p>
        </div>
        <Dialog open={isCreateDialogOpen} onOpenChange={setIsCreateDialogOpen}>
          <DialogTrigger asChild>
            <Button className="bg-primary hover:bg-primary/90">
              <Plus className="h-4 w-4 mr-2" />
              Nouvelle opportunité
            </Button>
          </DialogTrigger>
          <DialogContent className="max-w-2xl">
            <DialogHeader>
              <DialogTitle>Créer une nouvelle opportunité</DialogTitle>
            </DialogHeader>
            <div className="grid grid-cols-2 gap-4">
              <div>
                <Label htmlFor="title">Titre de l'opportunité</Label>
                <Input
                  id="title"
                  value={newOpportunity.title}
                  onChange={(e) => setNewOpportunity({...newOpportunity, title: e.target.value})}
                  placeholder="Titre de l'opportunité"
                />
              </div>
              <div>
                <Label htmlFor="status">Statut</Label>
                <Select
                  value={newOpportunity.status}
                  onValueChange={(value) => setNewOpportunity({...newOpportunity, status: value as any})}
                >
                  <SelectTrigger>
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="todo">À faire</SelectItem>
                    <SelectItem value="in_progress">En cours</SelectItem>
                    <SelectItem value="done">Terminé</SelectItem>
                    <SelectItem value="cancelled">Annulé</SelectItem>
                  </SelectContent>
                </Select>
              </div>
              <div>
                <Label htmlFor="priority">Priorité</Label>
                <Select
                  value={newOpportunity.priority}
                  onValueChange={(value) => setNewOpportunity({...newOpportunity, priority: value as any})}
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
              <div>
                <Label htmlFor="due_date">Date d'échéance</Label>
                <Input
                  id="due_date"
                  type="date"
                  value={newOpportunity.due_date}
                  onChange={(e) => setNewOpportunity({...newOpportunity, due_date: e.target.value})}
                />
              </div>
              <div className="col-span-2">
                <Label htmlFor="assignee">Assigné à</Label>
                <Select
                  value={newOpportunity.assignee_id ?? 'unassigned'}
                  onValueChange={(value) =>
                    setNewOpportunity({ ...newOpportunity, assignee_id: value === 'unassigned' ? undefined : value })
                  }
                  disabled={selectableContacts.length === 0}
                >
                  <SelectTrigger>
                    <SelectValue placeholder={selectableContacts.length === 0 ? "Aucun contact disponible" : "Sélectionner un contact"} />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="unassigned">Non assigné</SelectItem>
                    {selectableContacts.length === 0 ? (
                      <SelectItem value="__empty" disabled>
                        Aucun contact disponible
                      </SelectItem>
                    ) : (
                      selectableContacts.map((contact) => (
                        <SelectItem key={contact.id} value={contact.id}>
                          {contact.first_name} {contact.last_name || ''}
                        </SelectItem>
                      ))
                    )}
                  </SelectContent>
                </Select>
              </div>
              <div className="col-span-2">
                <Label htmlFor="description">Description</Label>
                <Textarea
                  id="description"
                  value={newOpportunity.description}
                  onChange={(e) => setNewOpportunity({...newOpportunity, description: e.target.value})}
                  placeholder="Description de l'opportunité"
                />
              </div>
              <div className="col-span-2">
                <Button onClick={handleCreateOpportunity} className="w-full">
                  Créer l'opportunité
                </Button>
              </div>
            </div>
          </DialogContent>
        </Dialog>
      </div>

      {/* Statistics Cards */}
      <div className="grid grid-cols-1 md:grid-cols-4 gap-6">
        <Card>
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Total Opportunités</CardTitle>
            <TrendingUp className="h-4 w-4 text-muted-foreground" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">{totalOpportunities}</div>
            <p className="text-xs text-muted-foreground">
              Toutes opportunités
            </p>
          </CardContent>
        </Card>
        
        <Card>
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Terminées</CardTitle>
            <Calendar className="h-4 w-4 text-muted-foreground" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">{completedOpportunities}</div>
            <p className="text-xs text-muted-foreground">
              Objectifs atteints
            </p>
          </CardContent>
        </Card>
        
        <Card>
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">En cours</CardTitle>
            <User className="h-4 w-4 text-muted-foreground" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">{inProgressOpportunities}</div>
            <p className="text-xs text-muted-foreground">
              En développement
            </p>
          </CardContent>
        </Card>
        
        <Card>
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">À faire</CardTitle>
            <Euro className="h-4 w-4 text-muted-foreground" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">{todoOpportunities}</div>
            <p className="text-xs text-muted-foreground">
              Nouvelles opportunités
            </p>
          </CardContent>
        </Card>
      </div>

      {/* Filters */}
      <div className="flex gap-4 items-center">
        <div className="flex-1 relative">
          <Search className="absolute left-3 top-1/2 transform -translate-y-1/2 text-muted-foreground h-4 w-4" />
          <Input
            placeholder="Rechercher une opportunité..."
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            className="pl-10"
          />
        </div>
        <Select value={filterStage} onValueChange={setFilterStage}>
          <SelectTrigger className="w-48">
            <SelectValue placeholder="Filtrer par étape" />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value="all">Tous les statuts</SelectItem>
            <SelectItem value="todo">À faire</SelectItem>
            <SelectItem value="in_progress">En cours</SelectItem>
            <SelectItem value="done">Terminé</SelectItem>
            <SelectItem value="cancelled">Annulé</SelectItem>
          </SelectContent>
        </Select>
      </div>

      {/* Opportunities List */}
      <div className="space-y-4">
        {isLoading ? (
          <Card>
            <CardContent className="flex items-center justify-center h-32">
              <Loader2 className="h-6 w-6 animate-spin mr-2" />
              <p className="text-muted-foreground">Chargement des opportunités...</p>
            </CardContent>
          </Card>
        ) : filteredOpportunities.length === 0 ? (
          <Card>
            <CardContent className="flex items-center justify-center h-32">
              <p className="text-muted-foreground">Aucune opportunité trouvée</p>
            </CardContent>
          </Card>
        ) : (
          filteredOpportunities.map((opportunity) => (
            <Card key={opportunity.id} className="hover:shadow-md transition-shadow">
              <CardContent className="p-6">
                <div className="flex items-start justify-between">
                  <div className="flex-1">
                    <div className="flex items-center gap-3 mb-2">
                      <h3 className="text-xl font-semibold text-foreground">{opportunity.title}</h3>
                      <Badge className={stageConfig[opportunity.status]?.color || 'bg-gray-100 text-gray-800'}>
                        {stageConfig[opportunity.status]?.label || opportunity.status}
                      </Badge>
                      <Badge className={priorityConfig[opportunity.priority].color}>
                        {priorityConfig[opportunity.priority].label}
                      </Badge>
                    </div>
                    <p className="text-muted-foreground mb-3">{opportunity.description || 'Aucune description'}</p>
                    <div className="grid grid-cols-2 md:grid-cols-3 gap-4 text-sm">
                      <div>
                        <span className="text-muted-foreground">Assigné à:</span>
                        <p className="font-medium">{opportunity.assignee?.first_name} {opportunity.assignee?.last_name || 'Non assigné'}</p>
                      </div>
                      <div>
                        <span className="text-muted-foreground">Créé par:</span>
                        <p className="font-medium">{opportunity.creator?.first_name} {opportunity.creator?.last_name}</p>
                      </div>
                      <div>
                        <span className="text-muted-foreground">Échéance:</span>
                        <p className="font-medium">{opportunity.due_date ? new Date(opportunity.due_date).toLocaleDateString('fr-FR') : 'Non définie'}</p>
                      </div>
                    </div>
                  </div>
                  <div className="flex gap-2 ml-4">
                    <Button variant="outline" size="sm" onClick={() => openEditDialog(opportunity)}>
                      <Edit className="h-4 w-4" />
                    </Button>
                    <Button variant="outline" size="sm" onClick={() => handleDeleteOpportunity(opportunity)}>
                      <Trash2 className="h-4 w-4" />
                    </Button>
                  </div>
                </div>
              </CardContent>
            </Card>
          ))
        )}
      </div>

      <Dialog open={isEditDialogOpen} onOpenChange={setIsEditDialogOpen}>
        <DialogContent className="max-w-2xl">
          <DialogHeader>
            <DialogTitle>Modifier l'opportunité</DialogTitle>
          </DialogHeader>
          <div className="grid grid-cols-2 gap-4">
            <div>
              <Label htmlFor="edit-title">Titre</Label>
              <Input
                id="edit-title"
                value={editOpportunity.title}
                onChange={(e) => setEditOpportunity({ ...editOpportunity, title: e.target.value })}
                placeholder="Titre de l'opportunité"
              />
            </div>
            <div>
              <Label htmlFor="edit-status">Statut</Label>
              <Select
                value={editOpportunity.status}
                onValueChange={(value) => setEditOpportunity({ ...editOpportunity, status: value as any })}
              >
                <SelectTrigger>
                  <SelectValue />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="todo">À faire</SelectItem>
                  <SelectItem value="in_progress">En cours</SelectItem>
                  <SelectItem value="done">Terminé</SelectItem>
                  <SelectItem value="cancelled">Annulé</SelectItem>
                </SelectContent>
              </Select>
            </div>
            <div>
              <Label htmlFor="edit-priority">Priorité</Label>
              <Select
                value={editOpportunity.priority}
                onValueChange={(value) => setEditOpportunity({ ...editOpportunity, priority: value as any })}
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
            <div>
              <Label htmlFor="edit-due-date">Date d'échéance</Label>
              <Input
                id="edit-due-date"
                type="date"
                value={editOpportunity.due_date}
                onChange={(e) => setEditOpportunity({ ...editOpportunity, due_date: e.target.value })}
              />
            </div>
            <div>
              <Label htmlFor="edit-assignee">Assigné à</Label>
              <Select
                value={editOpportunity.assignee_id ?? 'unassigned'}
                onValueChange={(value) =>
                  setEditOpportunity({ ...editOpportunity, assignee_id: value === 'unassigned' ? undefined : value })
                }
                disabled={selectableContacts.length === 0}
              >
                <SelectTrigger>
                  <SelectValue placeholder={selectableContacts.length === 0 ? "Aucun contact disponible" : "Sélectionner un contact"} />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="unassigned">Non assigné</SelectItem>
                  {selectableContacts.length === 0 ? (
                    <SelectItem value="__empty" disabled>
                      Aucun contact disponible
                    </SelectItem>
                  ) : (
                    selectableContacts.map((contact) => (
                      <SelectItem key={contact.id} value={contact.id}>
                        {contact.first_name} {contact.last_name || ''}
                      </SelectItem>
                    ))
                  )}
                </SelectContent>
              </Select>
            </div>
            <div className="col-span-2">
              <Label htmlFor="edit-description">Description</Label>
              <Textarea
                id="edit-description"
                value={editOpportunity.description}
                onChange={(e) => setEditOpportunity({ ...editOpportunity, description: e.target.value })}
                placeholder="Description de l'opportunité"
              />
            </div>
            <div className="col-span-2">
              <Button onClick={handleUpdateOpportunity} className="w-full">
                Enregistrer les modifications
              </Button>
            </div>
          </div>
        </DialogContent>
      </Dialog>
    </div>
  );
}