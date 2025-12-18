import React, { useState, useEffect, useCallback } from 'react';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import {
  BarChart3,
  Download,
  TrendingUp,
  Users,
  Target,
  Euro,
  Calendar,
  MessageSquare,
  PieChart as PieChartIcon,
} from 'lucide-react';
import { useToast } from '@/hooks/use-toast';
import api from '@/lib/api';

interface Stats {
  totalContacts: number;
  totalInteractions: number;
  totalOpportunities: number;
  totalRevenue: number;
  conversionRate: number;
  avgDealSize: number;
  interactionsByType: Record<string, number>;
  opportunitiesByStatus: Record<string, number>;
}

type InteractionApiResponse = {
  types?: string[];
};

type DealApiResponse = {
  stage?: string;
  status?: string;
  amount?: number;
};

type PaginatedPayload<T> = {
  items?: T[];
  total?: number;
};

export default function Reports() {
  const [stats, setStats] = useState<Stats>({
    totalContacts: 0,
    totalInteractions: 0,
    totalOpportunities: 0,
    totalRevenue: 0,
    conversionRate: 0,
    avgDealSize: 0,
    interactionsByType: {},
    opportunitiesByStatus: {},
  });
  const [isLoading, setIsLoading] = useState(true);
  const { toast } = useToast();

  const fetchReportData = useCallback(async () => {
    try {
      setIsLoading(true);

      const [contactsResponse, interactionsResponse, dealsResponse] = await Promise.all([
        api.get('/contacts', { params: { pageSize: 500 } }),
        api.get('/interactions', { params: { pageSize: 500 } }),
        api.get('/deals', { params: { pageSize: 500 } })
      ]);

      const extractItems = <T,>(payload: unknown): T[] => {
        if (Array.isArray(payload)) return payload as T[];
        if (payload && typeof payload === 'object' && Array.isArray((payload as PaginatedPayload<T>).items)) {
          return ((payload as PaginatedPayload<T>).items ?? []) as T[];
        }
        return [];
      };

      const contactsCount =
        typeof (contactsResponse.data as PaginatedPayload<unknown>)?.total === 'number'
          ? (contactsResponse.data as PaginatedPayload<unknown>).total ?? 0
          : extractItems(contactsResponse.data).length;

      const interactionsPayload = extractItems<InteractionApiResponse>(interactionsResponse.data);

      const interactionsByType: Record<string, number> = {};
      interactionsPayload.forEach((interaction) => {
        const types: string[] = interaction.types ?? [];
        if (types.length === 0) {
          interactionsByType['Autre'] = (interactionsByType['Autre'] || 0) + 1;
        } else {
          types.forEach((type: string) => {
            interactionsByType[type] = (interactionsByType[type] || 0) + 1;
          });
        }
      });

      const dealsPayload = extractItems<DealApiResponse>(dealsResponse.data);

      const opportunitiesByStatus: Record<string, number> = {};
      let totalRevenue = 0;
      let wonDeals = 0;

      dealsPayload.forEach((deal) => {
        const stage = deal.stage || deal.status || 'new';
        opportunitiesByStatus[stage] = (opportunitiesByStatus[stage] || 0) + 1;

        if (['done', 'won', 'closed'].includes(stage)) {
          totalRevenue += deal.amount ?? 0;
          wonDeals++;
        }
      });

      const totalOpps = dealsPayload.length;
      const conversionRate = totalOpps > 0 ? (wonDeals / totalOpps) * 100 : 0;
      const avgDealSize = wonDeals > 0 ? totalRevenue / wonDeals : 0;

      setStats({
        totalContacts: contactsCount,
        totalInteractions: interactionsPayload.length,
        totalOpportunities: totalOpps,
        totalRevenue,
        conversionRate,
        avgDealSize,
        interactionsByType,
        opportunitiesByStatus,
      });
    } catch (error) {
      console.error('Erreur lors du chargement des rapports:', error);
      toast({
        title: 'Erreur',
        description: 'Impossible de charger les données',
        variant: 'destructive',
      });
    } finally {
      setIsLoading(false);
    }
  }, [toast]);

  useEffect(() => {
    fetchReportData();
  }, [fetchReportData]);

  const formatCurrency = (value: number) => {
    return new Intl.NumberFormat('fr-FR', {
      style: 'currency',
      currency: 'EUR',
    }).format(value);
  };

  const exportReport = () => {
    const reportData = {
      generatedAt: new Date().toISOString(),
      stats,
    };

    const dataStr = JSON.stringify(reportData, null, 2);
    const dataUri = 'data:application/json;charset=utf-8,' + encodeURIComponent(dataStr);

    const exportFileDefaultName = `rapport-crm-${new Date().toISOString().split('T')[0]}.json`;

    const linkElement = document.createElement('a');
    linkElement.setAttribute('href', dataUri);
    linkElement.setAttribute('download', exportFileDefaultName);
    linkElement.click();

    toast({
      title: 'Rapport exporté',
      description: 'Le rapport a été téléchargé avec succès.',
    });
  };

  if (isLoading) {
    return (
      <div className="flex items-center justify-center h-96">
        <div className="text-center space-y-4">
          <div className="animate-spin rounded-full h-12 w-12 border-b-2 border-primary mx-auto"></div>
          <p className="text-muted-foreground">Génération des rapports...</p>
        </div>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-3xl font-bold">Rapports et Analytics</h1>
          <p className="text-muted-foreground">
            Analyse détaillée de vos performances commerciales
          </p>
        </div>
        <Button onClick={exportReport}>
          <Download className="h-4 w-4 mr-2" />
          Exporter
        </Button>
      </div>

      {/* Key Metrics */}
      <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-4">
        <Card>
          <CardHeader className="pb-2">
            <div className="flex items-center justify-between">
              <CardTitle className="text-sm font-medium text-muted-foreground">
                Groupes
              </CardTitle>
              <Users className="h-4 w-4 text-primary" />
            </div>
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">{stats.totalContacts}</div>
            <p className="text-xs text-muted-foreground">Équipes actives</p>
          </CardContent>
        </Card>

        <Card>
          <CardHeader className="pb-2">
            <div className="flex items-center justify-between">
              <CardTitle className="text-sm font-medium text-muted-foreground">
                Interactions
              </CardTitle>
              <MessageSquare className="h-4 w-4 text-info" />
            </div>
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">{stats.totalInteractions}</div>
            <p className="text-xs text-muted-foreground">Total enregistrées</p>
          </CardContent>
        </Card>

        <Card>
          <CardHeader className="pb-2">
            <div className="flex items-center justify-between">
              <CardTitle className="text-sm font-medium text-muted-foreground">
                Chiffre d'affaires
              </CardTitle>
              <Euro className="h-4 w-4 text-success" />
            </div>
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">{formatCurrency(stats.totalRevenue)}</div>
            <p className="text-xs text-muted-foreground">Opportunités gagnées</p>
          </CardContent>
        </Card>

        <Card>
          <CardHeader className="pb-2">
            <div className="flex items-center justify-between">
              <CardTitle className="text-sm font-medium text-muted-foreground">
                Taux de conversion
              </CardTitle>
              <TrendingUp className="h-4 w-4 text-accent" />
            </div>
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">{stats.conversionRate.toFixed(1)}%</div>
            <p className="text-xs text-muted-foreground">Performance globale</p>
          </CardContent>
        </Card>
      </div>

      {/* Detailed Reports */}
      <Tabs defaultValue="interactions" className="space-y-4">
        <TabsList>
          <TabsTrigger value="interactions">Interactions</TabsTrigger>
          <TabsTrigger value="opportunities">Opportunités</TabsTrigger>
          <TabsTrigger value="performance">Performance</TabsTrigger>
        </TabsList>

        <TabsContent value="interactions" className="space-y-4">
          <Card>
            <CardHeader>
              <CardTitle>Répartition des interactions</CardTitle>
              <CardDescription>Par type d'interaction</CardDescription>
            </CardHeader>
            <CardContent>
              <div className="space-y-4">
                {Object.entries(stats.interactionsByType).map(([type, count]) => (
                  <div key={type} className="flex items-center justify-between">
                    <div className="flex items-center gap-3">
                      <MessageSquare className="h-4 w-4 text-muted-foreground" />
                      <span className="font-medium">{type}</span>
                    </div>
                    <div className="flex items-center gap-2">
                      <Badge variant="secondary">{count}</Badge>
                      <span className="text-sm text-muted-foreground">
                        {((count / stats.totalInteractions) * 100).toFixed(0)}%
                      </span>
                    </div>
                  </div>
                ))}
              </div>
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="opportunities" className="space-y-4">
          <div className="grid gap-4 md:grid-cols-2">
            <Card>
              <CardHeader>
                <CardTitle>Statut des opportunités</CardTitle>
                <CardDescription>Répartition par statut</CardDescription>
              </CardHeader>
              <CardContent>
                <div className="space-y-3">
                  {Object.entries(stats.opportunitiesByStatus).map(([status, count]) => {
                    const statusLabels: Record<string, string> = {
                      todo: 'Nouveau',
                      in_progress: 'En cours',
                      done: 'Gagné',
                      cancelled: 'Perdu',
                    };
                    return (
                      <div key={status} className="flex items-center justify-between">
                        <span className="font-medium">{statusLabels[status] || status}</span>
                        <Badge variant="outline">{count}</Badge>
                      </div>
                    );
                  })}
                </div>
              </CardContent>
            </Card>

            <Card>
              <CardHeader>
                <CardTitle>Indicateurs clés</CardTitle>
                <CardDescription>Métriques commerciales</CardDescription>
              </CardHeader>
              <CardContent className="space-y-3">
                <div className="flex justify-between">
                  <span className="text-sm text-muted-foreground">Total opportunités</span>
                  <span className="font-semibold">{stats.totalOpportunities}</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-sm text-muted-foreground">Taille moyenne deal</span>
                  <span className="font-semibold">{formatCurrency(stats.avgDealSize)}</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-sm text-muted-foreground">Taux de conversion</span>
                  <span className="font-semibold">{stats.conversionRate.toFixed(1)}%</span>
                </div>
                <div className="flex justify-between">
                  <span className="text-sm text-muted-foreground">Chiffre d'affaires</span>
                  <span className="font-semibold text-success">
                    {formatCurrency(stats.totalRevenue)}
                  </span>
                </div>
              </CardContent>
            </Card>
          </div>
        </TabsContent>

        <TabsContent value="performance" className="space-y-4">
          <Card>
            <CardHeader>
              <CardTitle>Analyse de performance</CardTitle>
              <CardDescription>Vue d'ensemble de l'activité</CardDescription>
            </CardHeader>
            <CardContent>
              <div className="space-y-6">
                <div>
                  <h4 className="font-semibold mb-3">Activité globale</h4>
                  <div className="grid gap-3 md:grid-cols-3">
                    <div className="p-4 rounded-lg bg-primary/5 border border-primary/20">
                      <div className="flex items-center justify-between">
                        <span className="text-sm text-muted-foreground">Interactions</span>
                        <MessageSquare className="h-4 w-4 text-primary" />
                      </div>
                      <p className="text-2xl font-bold mt-2">{stats.totalInteractions}</p>
                    </div>
                    <div className="p-4 rounded-lg bg-success/5 border border-success/20">
                      <div className="flex items-center justify-between">
                        <span className="text-sm text-muted-foreground">Opportunités</span>
                        <Target className="h-4 w-4 text-success" />
                      </div>
                      <p className="text-2xl font-bold mt-2">{stats.totalOpportunities}</p>
                    </div>
                    <div className="p-4 rounded-lg bg-accent/5 border border-accent/20">
                      <div className="flex items-center justify-between">
                        <span className="text-sm text-muted-foreground">Équipes</span>
                        <Users className="h-4 w-4 text-accent" />
                      </div>
                      <p className="text-2xl font-bold mt-2">{stats.totalContacts}</p>
                    </div>
                  </div>
                </div>

                <div>
                  <h4 className="font-semibold mb-3">Résultats financiers</h4>
                  <div className="p-6 rounded-lg bg-gradient-to-br from-success/10 to-success/5 border border-success/20">
                    <div className="flex items-center justify-between mb-2">
                      <span className="text-sm text-muted-foreground">
                        Chiffre d'affaires total
                      </span>
                      <Euro className="h-5 w-5 text-success" />
                    </div>
                    <p className="text-3xl font-bold text-success">
                      {formatCurrency(stats.totalRevenue)}
                    </p>
                    <p className="text-sm text-muted-foreground mt-2">
                      Moyenne par deal : {formatCurrency(stats.avgDealSize)}
                    </p>
                  </div>
                </div>
              </div>
            </CardContent>
          </Card>
        </TabsContent>
      </Tabs>
    </div>
  );
}
