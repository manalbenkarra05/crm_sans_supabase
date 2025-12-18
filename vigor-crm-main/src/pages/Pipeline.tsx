import React, { useState, useEffect, useCallback } from 'react';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { ScrollArea } from '@/components/ui/scroll-area';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Plus, Euro, Calendar, User, TrendingUp, Filter } from 'lucide-react';
import { useToast } from '@/hooks/use-toast';
import { useAuth } from '@/contexts/AuthContext';
import api from '@/lib/api';
import { contactsService, type Contact } from '@/services/crmService';

interface Opportunity {
  id: string;
  title: string;
  description?: string;
  status: string;
  priority: 'low' | 'medium' | 'high';
  value: number;
  assignee: string;
  dueDate?: string;
}

type DealApiResponse = {
  id: string;
  title?: string;
  stage?: string;
  ownerId?: string;
  amount?: number;
  closeDate?: string;
  customerId?: string;
  customerName?: string;
};

const PIPELINE_STAGES = [
  { id: 'new', label: 'Nouveau', color: 'bg-blue-500' },
  { id: 'qualified', label: 'Qualifié', color: 'bg-teal-500' },
  { id: 'in_progress', label: 'En cours', color: 'bg-yellow-500' },
  { id: 'proposal', label: 'Proposition', color: 'bg-purple-500' },
  { id: 'done', label: 'Gagné', color: 'bg-green-500' },
  { id: 'cancelled', label: 'Perdu', color: 'bg-red-500' },
];

const PRIORITY_COLORS = {
  high: 'bg-red-100 text-red-800 border-red-300',
  medium: 'bg-yellow-100 text-yellow-800 border-yellow-300',
  low: 'bg-blue-100 text-blue-800 border-blue-300',
};

export default function Pipeline() {
  const [opportunities, setOpportunities] = useState<Record<string, Opportunity[]>>({
    new: [],
    qualified: [],
    in_progress: [],
    proposal: [],
    done: [],
    cancelled: [],
  });
  const [isLoading, setIsLoading] = useState(true);
  const [isCreateDialogOpen, setIsCreateDialogOpen] = useState(false);
  const [contacts, setContacts] = useState<Contact[]>([]);
  const [newDeal, setNewDeal] = useState({
    title: '',
    customerId: undefined as string | undefined,
    amount: '',
    stage: 'new' as string,
    closeDate: '',
  });
  const { toast } = useToast();
  const { user } = useAuth();

  const fetchOpportunities = useCallback(async () => {
    try {
      setIsLoading(true);
      const response = await api.get('/deals', { params: { pageSize: 200 } });
      const payload = Array.isArray(response.data)
        ? response.data
        : response.data?.items ?? [];

      const formattedOpportunities: Opportunity[] = (payload as DealApiResponse[]).map((deal) => ({
        id: deal.id,
        title: deal.title ?? 'Opportunité',
        description: deal.customerName ? `Client: ${deal.customerName}` : (deal.customerId ? `Client: ${deal.customerId}` : 'Aucun client'),
        status: deal.stage ?? 'new',
        priority: 'medium',
        value: Number(deal.amount ?? 0),
        assignee: deal.ownerId ? `#${String(deal.ownerId).slice(0, 5)}` : 'Non assigné',
        dueDate: deal.closeDate
      }));

      const grouped = PIPELINE_STAGES.reduce((acc, stage) => {
        acc[stage.id] = formattedOpportunities.filter(
          (opp: Opportunity) => opp.status === stage.id
        );
        return acc;
      }, {} as Record<string, Opportunity[]>);

      setOpportunities(grouped);
    } catch (error) {
      console.error('Erreur lors du chargement des opportunités:', error);
      toast({
        title: 'Erreur',
        description: 'Impossible de charger les opportunités',
        variant: 'destructive',
      });
    } finally {
      setIsLoading(false);
    }
  }, [toast]);

  useEffect(() => {
    fetchOpportunities();
    loadContacts();
  }, [fetchOpportunities]);

  const loadContacts = async () => {
    try {
      const data = await contactsService.getAll();
      setContacts(Array.isArray(data) ? data : []);
    } catch (error) {
      console.error('Error loading contacts:', error);
    }
  };

  const handleCreateDeal = async () => {
    if (!newDeal.title) {
      toast({
        title: 'Erreur',
        description: 'Veuillez remplir le titre',
        variant: 'destructive',
      });
      return;
    }

    try {
      const dealData: any = {
        Title: newDeal.title,
        Stage: newDeal.stage || 'new',
        OwnerId: user?.id || '',
      };

      if (newDeal.customerId) {
        dealData.CustomerId = newDeal.customerId;
      }
      if (newDeal.amount) {
        dealData.Amount = parseFloat(newDeal.amount);
      }
      if (newDeal.closeDate) {
        dealData.CloseDate = newDeal.closeDate;
      }

      await api.post('/deals', dealData);

      setNewDeal({
        title: '',
        customerId: undefined,
        amount: '',
        stage: 'new',
        closeDate: '',
      });
      setIsCreateDialogOpen(false);
      await fetchOpportunities();

      toast({
        title: 'Succès',
        description: 'L\'opportunité a été créée avec succès',
      });
    } catch (error: any) {
      console.error('Error creating deal:', error);
      toast({
        title: 'Erreur',
        description: error?.response?.data?.message || 'Impossible de créer l\'opportunité',
        variant: 'destructive',
      });
    }
  };

  const getTotalValue = (stage: string) => {
    return opportunities[stage].reduce((sum, opp) => sum + opp.value, 0);
  };

  const formatCurrency = (value: number) => {
    return new Intl.NumberFormat('fr-FR', {
      style: 'currency',
      currency: 'EUR',
    }).format(value);
  };

  const formatDate = (dateString: string) => {
    if (!dateString) return 'Non défini';
    return new Date(dateString).toLocaleDateString('fr-FR');
  };

  if (isLoading) {
    return (
      <div className="flex items-center justify-center h-96">
        <div className="text-center space-y-4">
          <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-primary mx-auto"></div>
          <p className="text-muted-foreground">Chargement du pipeline...</p>
        </div>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-3xl font-bold">Pipeline de ventes</h1>
          <p className="text-muted-foreground">Visualisez et gérez vos opportunités</p>
        </div>
        <div className="flex gap-2">
          <Button variant="outline">
            <Filter className="h-4 w-4 mr-2" />
            Filtrer
          </Button>
          <Button onClick={() => setIsCreateDialogOpen(true)}>
            <Plus className="h-4 w-4 mr-2" />
            Nouvelle opportunité
          </Button>
        </div>
      </div>

      {/* Summary Cards */}
      <div className="grid gap-4 md:grid-cols-4">
        {PIPELINE_STAGES.map((stage) => (
          <Card key={stage.id}>
            <CardHeader className="pb-2">
              <div className="flex items-center justify-between">
                <span className={`w-3 h-3 rounded-full ${stage.color}`}></span>
                <Badge variant="secondary">{opportunities[stage.id].length}</Badge>
              </div>
            </CardHeader>
            <CardContent>
              <div className="space-y-1">
                <p className="text-sm font-medium">{stage.label}</p>
                <p className="text-2xl font-bold">
                  {formatCurrency(getTotalValue(stage.id))}
                </p>
              </div>
            </CardContent>
          </Card>
        ))}
      </div>

      {/* Pipeline Board */}
      <div className="grid gap-4 md:grid-cols-4">
        {PIPELINE_STAGES.map((stage) => (
          <div key={stage.id} className="space-y-3">
            <div className="flex items-center gap-2">
              <div className={`w-2 h-2 rounded-full ${stage.color}`}></div>
              <h3 className="font-semibold">{stage.label}</h3>
              <Badge variant="outline">{opportunities[stage.id].length}</Badge>
            </div>

            <ScrollArea className="h-[600px]">
              <div className="space-y-3 pr-4">
                {opportunities[stage.id].length === 0 ? (
                  <Card className="border-dashed">
                    <CardContent className="p-6 text-center text-muted-foreground text-sm">
                      Aucune opportunité
                    </CardContent>
                  </Card>
                ) : (
                  opportunities[stage.id].map((opp) => (
                    <Card
                      key={opp.id}
                      className="cursor-pointer hover:shadow-md transition-all border-l-4"
                      style={{
                        borderLeftColor:
                          PIPELINE_STAGES.find((s) => s.id === stage.id)?.color.replace(
                            'bg-',
                            ''
                          ) || '',
                      }}
                    >
                      <CardContent className="p-4 space-y-3">
                        <div className="space-y-2">
                          <h4 className="font-semibold text-sm leading-tight">{opp.title}</h4>
                          <p className="text-xs text-muted-foreground line-clamp-2">
                            {opp.description}
                          </p>
                        </div>

                        <div className="space-y-2">
                          <div className="flex items-center justify-between">
                            <div className="flex items-center gap-1 text-xs">
                              <Euro className="h-3 w-3" />
                              <span className="font-semibold">{formatCurrency(opp.value)}</span>
                            </div>
                            <Badge
                              className={`text-xs ${PRIORITY_COLORS[opp.priority as keyof typeof PRIORITY_COLORS]}`}
                            >
                              {opp.priority === 'high'
                                ? 'Haute'
                                : opp.priority === 'medium'
                                ? 'Moyenne'
                                : 'Basse'}
                            </Badge>
                          </div>

                          <div className="flex items-center gap-2 text-xs text-muted-foreground">
                            <User className="h-3 w-3" />
                            <span>{opp.assignee}</span>
                          </div>

                          <div className="flex items-center gap-2 text-xs text-muted-foreground">
                            <Calendar className="h-3 w-3" />
                            <span>{formatDate(opp.dueDate)}</span>
                          </div>
                        </div>
                      </CardContent>
                    </Card>
                  ))
                )}
              </div>
            </ScrollArea>
          </div>
        ))}
      </div>

      {/* Create Deal Dialog */}
      <Dialog open={isCreateDialogOpen} onOpenChange={setIsCreateDialogOpen}>
        <DialogContent className="max-w-2xl">
          <DialogHeader>
            <DialogTitle>Nouvelle opportunité</DialogTitle>
          </DialogHeader>
          <div className="grid gap-4 py-4">
            <div className="grid gap-2">
              <Label htmlFor="title">Titre *</Label>
              <Input
                id="title"
                placeholder="Titre de l'opportunité"
                value={newDeal.title}
                onChange={(e) => setNewDeal({ ...newDeal, title: e.target.value })}
              />
            </div>
            <div className="grid gap-2">
              <Label htmlFor="customer">Client</Label>
              <Select
                value={newDeal.customerId ?? 'none'}
                onValueChange={(value) =>
                  setNewDeal({ ...newDeal, customerId: value === 'none' ? undefined : value })
                }
              >
                <SelectTrigger>
                  <SelectValue placeholder="Sélectionner un client" />
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value="none">Aucun client</SelectItem>
                  {contacts.map((contact) => (
                    <SelectItem key={contact.id} value={contact.id}>
                      {contact.first_name} {contact.last_name || ''}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
            </div>
            <div className="grid grid-cols-2 gap-4">
              <div className="grid gap-2">
                <Label htmlFor="amount">Montant (€)</Label>
                <Input
                  id="amount"
                  type="number"
                  placeholder="0.00"
                  value={newDeal.amount}
                  onChange={(e) => setNewDeal({ ...newDeal, amount: e.target.value })}
                />
              </div>
              <div className="grid gap-2">
                <Label htmlFor="stage">Étape</Label>
                <Select
                  value={newDeal.stage}
                  onValueChange={(value) => setNewDeal({ ...newDeal, stage: value })}
                >
                  <SelectTrigger>
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    {PIPELINE_STAGES.map((stage) => (
                      <SelectItem key={stage.id} value={stage.id}>
                        {stage.label}
                      </SelectItem>
                    ))}
                  </SelectContent>
                </Select>
              </div>
            </div>
            <div className="grid gap-2">
              <Label htmlFor="closeDate">Date de clôture prévue</Label>
              <Input
                id="closeDate"
                type="date"
                value={newDeal.closeDate}
                onChange={(e) => setNewDeal({ ...newDeal, closeDate: e.target.value })}
              />
            </div>
            <div className="flex justify-end gap-2 pt-4">
              <Button variant="outline" onClick={() => setIsCreateDialogOpen(false)}>
                Annuler
              </Button>
              <Button onClick={handleCreateDeal}>Créer</Button>
            </div>
          </div>
        </DialogContent>
      </Dialog>
    </div>
  );
}
