import React, { useState, useEffect, useCallback } from 'react';
import { Card, CardContent, CardHeader, CardTitle, CardDescription } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogTrigger } from '@/components/ui/dialog';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { 
  Users, Shield, TrendingUp, DollarSign, Activity, 
  UserPlus, Trash2, Edit, Award, Trophy, Star,
  Calendar, BarChart3, Settings, Database
} from 'lucide-react';
import { useToast } from '@/hooks/use-toast';
import api from '@/lib/api';

interface AdminUser {
  id: string;
  firstName?: string;
  lastName?: string;
  email: string;
  phone?: string;
  isActive: boolean;
  createdAt?: string;
  roles: string[];
}

interface DealSummary {
  id: string;
  title: string;
  stage: string;
  ownerId: string;
  amount?: number;
  closeDate?: string;
}

type AdminUserApi = {
  id: string;
  firstName?: string;
  lastName?: string;
  email: string;
  phone?: string;
  isActive?: boolean;
  createdAt?: string;
  roles?: string[];
};

type DealApi = {
  id: string;
  title?: string;
  stage?: string;
  ownerId?: string;
  amount?: number;
  closeDate?: string;
  customerId?: string;
};

interface Performer {
  userId: string;
  email?: string;
  firstName?: string;
  lastName?: string;
  totalDeals: number;
  wonDeals: number;
  totalValue: number;
  score: number;
  rank: number;
}

export default function Admin() {
  const [users, setUsers] = useState<AdminUser[]>([]);
  const [stats, setStats] = useState({
    totalUsers: 0,
    activeUsers: 0,
    totalOpportunities: 0,
    totalRevenue: 0,
    monthlyGrowth: 0
  });
  const [selectedQuarter, setSelectedQuarter] = useState('Q1-2025');
  const [topPerformers, setTopPerformers] = useState<Performer[]>([]);
  const [isLoadingPerformers, setIsLoadingPerformers] = useState(false);
  const { toast } = useToast();

  const parseQuarter = (quarterStr: string): { year: number; quarter: number } => {
    // Format: "Q1-2025"
    const match = quarterStr.match(/Q(\d)-(\d{4})/);
    if (match) {
      return { quarter: parseInt(match[1]), year: parseInt(match[2]) };
    }
    return { quarter: 1, year: 2025 }; // Default
  };

  const loadAdminData = useCallback(async () => {
    try {
      const [usersResponse, dealsResponse] = await Promise.all([
        api.get('/users', { params: { pageSize: 200 } }),
        api.get('/deals', { params: { pageSize: 200 } })
      ]);

      const extractItems = <T,>(payload: unknown): T[] => {
        if (Array.isArray(payload)) return payload as T[];
        if (payload && typeof payload === 'object' && Array.isArray((payload as { items?: unknown[] }).items)) {
          return ((payload as { items?: unknown[] }).items ?? []) as T[];
        }
        return [];
      };

      const usersPayload = extractItems<AdminUserApi>(usersResponse.data);
      const dealsPayload = extractItems<DealApi>(dealsResponse.data);

      const normalizedUsers: AdminUser[] = usersPayload.map((user) => ({
        id: user.id,
        firstName: user.firstName ?? '',
        lastName: user.lastName ?? '',
        email: user.email ?? '',
        phone: user.phone ?? '',
        isActive: user.isActive ?? false,
        createdAt: user.createdAt,
        roles: user.roles ?? []
      }));

      const normalizedDeals: DealSummary[] = dealsPayload.map((deal) => ({
        id: deal.id,
        title: deal.title ?? 'Deal',
        stage: deal.stage ?? 'new',
        ownerId: deal.ownerId ?? '',
        amount: deal.amount ?? 0,
        closeDate: deal.closeDate
      }));

      setUsers(normalizedUsers);

      const totalRevenue = normalizedDeals
        .filter((deal) => ['done', 'won', 'closed'].includes(deal.stage))
        .reduce((sum, deal) => sum + (deal.amount ?? 0), 0);

      setStats({
        totalUsers: normalizedUsers.length,
        activeUsers: normalizedUsers.filter((u) => u.isActive).length,
        totalOpportunities: normalizedDeals.length,
        totalRevenue,
        monthlyGrowth: 12.5
      });
    } catch (error) {
      console.error('Error loading admin data:', error);
      toast({
        title: "Erreur",
        description: "Impossible de charger les données administrateur",
        variant: "destructive"
      });
    }
  }, [toast]);

  const loadTopPerformers = useCallback(async () => {
    try {
      setIsLoadingPerformers(true);
      const { year, quarter } = parseQuarter(selectedQuarter);
      const response = await api.get(`/api/recognition/top-performers?year=${year}&quarter=${quarter}&limit=10`);
      
      const performers: Performer[] = (response.data || []).map((p: any) => ({
        userId: p.userId,
        email: p.email,
        firstName: p.firstName,
        lastName: p.lastName,
        totalDeals: 0, // Pas disponible dans l'API actuelle
        wonDeals: p.wonDeals,
        totalValue: p.totalValue,
        score: p.score,
        rank: p.rank
      }));

      setTopPerformers(performers);
    } catch (error) {
      console.error('Error loading top performers:', error);
      toast({
        title: "Erreur",
        description: "Impossible de charger les performances",
        variant: "destructive"
      });
    } finally {
      setIsLoadingPerformers(false);
    }
  }, [selectedQuarter, toast]);

  useEffect(() => {
    loadAdminData();
  }, [loadAdminData]);

  useEffect(() => {
    loadTopPerformers();
  }, [loadTopPerformers]);

  const handleSendCongratulation = async (userId: string) => {
    try {
      await api.post('/api/recognition/congratulate', {
        userId,
        badgeType: 'top_performer',
        reason: `Meilleur performer du ${selectedQuarter}`
      });
      
      toast({
        title: "Félicitations envoyées",
        description: "Le badge a été attribué avec succès"
      });
    } catch (error) {
      console.error('Error sending congratulation:', error);
      toast({
        title: "Erreur",
        description: "Impossible d'envoyer les félicitations",
        variant: "destructive"
      });
    }
  };

  const handleToggleUserStatus = async (userId: string, currentStatus: boolean) => {
    try {
      await api.patch(`/users/${userId}/status`, { isActive: !currentStatus });

      toast({
        title: "Statut mis à jour",
        description: "Le statut de l'utilisateur a été modifié"
      });

      loadAdminData();
    } catch (error) {
      toast({
        title: "Erreur",
        description: "Impossible de modifier le statut",
        variant: "destructive"
      });
    }
  };

  const formatCurrency = (value: number) => {
    return new Intl.NumberFormat('fr-FR', {
      style: 'currency',
      currency: 'DZD',
      minimumFractionDigits: 2,
      maximumFractionDigits: 2
    }).format(value);
  };

  return (
    <div className="space-y-6">
      {/* Header */}
      <div>
        <h1 className="text-3xl font-bold">Administration</h1>
        <p className="text-muted-foreground">Gestion complète du système CRM</p>
      </div>

      {/* Stats Cards */}
      <div className="grid gap-4 md:grid-cols-5">
        <Card>
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Utilisateurs</CardTitle>
            <Users className="h-4 w-4 text-muted-foreground" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">{stats.totalUsers}</div>
            <p className="text-xs text-muted-foreground">
              {stats.activeUsers} actifs
            </p>
          </CardContent>
        </Card>

        <Card>
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Opportunités</CardTitle>
            <TrendingUp className="h-4 w-4 text-muted-foreground" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">{stats.totalOpportunities}</div>
            <p className="text-xs text-muted-foreground">
              En cours
            </p>
          </CardContent>
        </Card>

        <Card>
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Revenu Total</CardTitle>
            <DollarSign className="h-4 w-4 text-muted-foreground" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">{formatCurrency(stats.totalRevenue)}</div>
            <p className="text-xs text-muted-foreground">
              Toutes opportunités
            </p>
          </CardContent>
        </Card>

        <Card>
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Croissance</CardTitle>
            <Activity className="h-4 w-4 text-muted-foreground" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">+{stats.monthlyGrowth}%</div>
            <p className="text-xs text-muted-foreground">
              Ce mois
            </p>
          </CardContent>
        </Card>

        <Card>
          <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
            <CardTitle className="text-sm font-medium">Système</CardTitle>
            <Database className="h-4 w-4 text-muted-foreground" />
          </CardHeader>
          <CardContent>
            <div className="text-2xl font-bold">OK</div>
            <p className="text-xs text-muted-foreground">
              En ligne
            </p>
          </CardContent>
        </Card>
      </div>

      {/* Tabs */}
      <Tabs defaultValue="users" className="w-full">
        <TabsList>
          <TabsTrigger value="users">
            <Users className="h-4 w-4 mr-2" />
            Utilisateurs
          </TabsTrigger>
          <TabsTrigger value="recognition">
            <Award className="h-4 w-4 mr-2" />
            Reconnaissance
          </TabsTrigger>
          <TabsTrigger value="roles">
            <Shield className="h-4 w-4 mr-2" />
            Rôles
          </TabsTrigger>
          <TabsTrigger value="system">
            <Settings className="h-4 w-4 mr-2" />
            Système
          </TabsTrigger>
        </TabsList>

        {/* Users Tab */}
        <TabsContent value="users" className="space-y-4">
          <Card>
            <CardHeader>
              <div className="flex items-center justify-between">
                <div>
                  <CardTitle>Gestion des utilisateurs</CardTitle>
                  <CardDescription>Liste complète des utilisateurs du système</CardDescription>
                </div>
                <Button>
                  <UserPlus className="h-4 w-4 mr-2" />
                  Nouvel utilisateur
                </Button>
              </div>
            </CardHeader>
            <CardContent>
              <Table>
                <TableHeader>
                  <TableRow>
                    <TableHead>Nom</TableHead>
                    <TableHead>Email</TableHead>
                    <TableHead>Téléphone</TableHead>
                    <TableHead>Statut</TableHead>
                    <TableHead>Créé le</TableHead>
                    <TableHead>Actions</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {users.map((user) => (
                    <TableRow key={user.id}>
                      <TableCell className="font-medium">
                        {user.firstName} {user.lastName}
                      </TableCell>
                      <TableCell>{user.email}</TableCell>
                      <TableCell>{user.phone || 'N/A'}</TableCell>
                      <TableCell>
                        <Badge variant={user.isActive ? "default" : "secondary"}>
                          {user.isActive ? 'Actif' : 'Inactif'}
                        </Badge>
                      </TableCell>
                      <TableCell>
                        {user.createdAt ? new Date(user.createdAt).toLocaleDateString('fr-FR') : 'N/A'}
                      </TableCell>
                      <TableCell>
                        <div className="flex gap-2">
                          <Button variant="outline" size="sm">
                            <Edit className="h-4 w-4" />
                          </Button>
                          <Button
                            variant="outline"
                            size="sm"
                            onClick={() => handleToggleUserStatus(user.id, user.isActive)}
                          >
                            {user.isActive ? 'Désactiver' : 'Activer'}
                          </Button>
                        </div>
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </CardContent>
          </Card>
        </TabsContent>

        {/* Recognition Tab */}
        <TabsContent value="recognition" className="space-y-4">
          <Card>
            <CardHeader>
              <div className="flex items-center justify-between">
                <div>
                  <CardTitle>Reconnaissance des employés</CardTitle>
                  <CardDescription>Sélectionnez le meilleur employé du trimestre</CardDescription>
                </div>
                <Select value={selectedQuarter} onValueChange={setSelectedQuarter}>
                  <SelectTrigger className="w-40">
                    <SelectValue />
                  </SelectTrigger>
                  <SelectContent>
                    <SelectItem value="Q1-2025">Q1 2025</SelectItem>
                    <SelectItem value="Q4-2024">Q4 2024</SelectItem>
                    <SelectItem value="Q3-2024">Q3 2024</SelectItem>
                    <SelectItem value="Q2-2024">Q2 2024</SelectItem>
                    <SelectItem value="Q1-2024">Q1 2024</SelectItem>
                  </SelectContent>
                </Select>
              </div>
            </CardHeader>
            <CardContent className="space-y-6">
              <div className="text-center p-8 bg-gradient-to-br from-yellow-50 to-amber-50 rounded-lg border-2 border-yellow-200">
                <Trophy className="h-16 w-16 text-yellow-500 mx-auto mb-4" />
                <h3 className="text-2xl font-bold mb-2">Top Performers - {selectedQuarter}</h3>
                <p className="text-muted-foreground">
                  Basé sur les deals gagnés et la valeur générée
                </p>
              </div>

              {isLoadingPerformers ? (
                <div className="text-center py-8">
                  <p className="text-muted-foreground">Chargement des performances...</p>
                </div>
              ) : topPerformers.length === 0 ? (
                <div className="text-center py-8">
                  <p className="text-muted-foreground">Aucun performer pour ce trimestre</p>
                </div>
              ) : (
                <div className="grid gap-4 md:grid-cols-3">
                  {topPerformers.slice(0, 3).map((performer, index) => {
                    const medals = ['🥇', '🥈', '🥉'];
                    const displayName = performer.firstName && performer.lastName 
                      ? `${performer.firstName} ${performer.lastName}`
                      : performer.email || 'Utilisateur';
                    
                    return (
                      <Card key={performer.userId} className={index === 0 ? 'border-yellow-300 bg-yellow-50/50' : ''}>
                        <CardContent className="pt-6 text-center">
                          <div className="text-4xl mb-2">{medals[index]}</div>
                          <h4 className="font-bold text-lg mb-1">{displayName}</h4>
                          <p className="text-sm text-muted-foreground mb-3">{performer.email}</p>
                          
                          <div className="space-y-2 text-sm">
                            <div className="flex justify-between">
                              <span>Deals gagnés:</span>
                              <Badge variant="secondary">{performer.wonDeals}</Badge>
                            </div>
                            <div className="flex justify-between">
                              <span>Valeur totale:</span>
                              <Badge variant="secondary">{formatCurrency(performer.totalValue)}</Badge>
                            </div>
                            <div className="flex justify-between">
                              <span>Score:</span>
                              <Badge className="bg-yellow-500">{Math.round(performer.score)}</Badge>
                            </div>
                          </div>

                          {index === 0 && (
                            <Button 
                              className="mt-4 w-full bg-yellow-500 hover:bg-yellow-600"
                              onClick={() => handleSendCongratulation(performer.userId)}
                            >
                              <Star className="h-4 w-4 mr-2" />
                              Envoyer félicitations
                            </Button>
                          )}
                        </CardContent>
                      </Card>
                    );
                  })}
                </div>
              )}

              <Card>
                <CardHeader>
                  <CardTitle className="text-lg">Tous les performers</CardTitle>
                </CardHeader>
                <CardContent>
                  <Table>
                    <TableHeader>
                      <TableRow>
                        <TableHead>Rang</TableHead>
                        <TableHead>Employé</TableHead>
                        <TableHead>Deals gagnés</TableHead>
                        <TableHead>Valeur totale</TableHead>
                        <TableHead>Score</TableHead>
                        <TableHead>Action</TableHead>
                      </TableRow>
                    </TableHeader>
                    <TableBody>
                      {isLoadingPerformers ? (
                        <TableRow>
                          <TableCell colSpan={6} className="text-center py-8">
                            <p className="text-muted-foreground">Chargement...</p>
                          </TableCell>
                        </TableRow>
                      ) : topPerformers.length === 0 ? (
                        <TableRow>
                          <TableCell colSpan={6} className="text-center py-8">
                            <p className="text-muted-foreground">Aucun performer pour ce trimestre</p>
                          </TableCell>
                        </TableRow>
                      ) : (
                        topPerformers.map((performer) => {
                          const displayName = performer.firstName && performer.lastName 
                            ? `${performer.firstName} ${performer.lastName}`
                            : performer.email || performer.userId;
                          
                          return (
                            <TableRow key={performer.userId}>
                              <TableCell className="font-bold">#{performer.rank}</TableCell>
                              <TableCell>{displayName}</TableCell>
                              <TableCell>{performer.wonDeals}</TableCell>
                              <TableCell>{formatCurrency(performer.totalValue)}</TableCell>
                              <TableCell>
                                <Badge>{Math.round(performer.score)}</Badge>
                              </TableCell>
                              <TableCell>
                                <Button 
                                  variant="outline" 
                                  size="sm"
                                  onClick={() => handleSendCongratulation(performer.userId)}
                                >
                                  <Award className="h-4 w-4 mr-2" />
                                  Féliciter
                                </Button>
                              </TableCell>
                            </TableRow>
                          );
                        })
                      )}
                    </TableBody>
                  </Table>
                </CardContent>
              </Card>
            </CardContent>
          </Card>
        </TabsContent>

        {/* Roles Tab */}
        <TabsContent value="roles" className="space-y-4">
          <Card>
            <CardHeader>
              <CardTitle>Gestion des rôles et permissions</CardTitle>
              <CardDescription>Configurez les rôles et leurs accès</CardDescription>
            </CardHeader>
            <CardContent>
              <div className="space-y-4">
                <div className="grid gap-4 md:grid-cols-3">
                  <Card>
                    <CardHeader>
                      <CardTitle className="text-lg">Admin</CardTitle>
                    </CardHeader>
                    <CardContent>
                      <p className="text-sm text-muted-foreground mb-4">
                        Accès complet au système
                      </p>
                      <ul className="text-sm space-y-1">
                        <li>✓ Gestion utilisateurs</li>
                        <li>✓ Configuration système</li>
                        <li>✓ Tous les modules</li>
                      </ul>
                    </CardContent>
                  </Card>

                  <Card>
                    <CardHeader>
                      <CardTitle className="text-lg">Manager</CardTitle>
                    </CardHeader>
                    <CardContent>
                      <p className="text-sm text-muted-foreground mb-4">
                        Gestion d'équipe
                      </p>
                      <ul className="text-sm space-y-1">
                        <li>✓ Voir équipe</li>
                        <li>✓ Rapports</li>
                        <li>✓ Opportunités</li>
                      </ul>
                    </CardContent>
                  </Card>

                  <Card>
                    <CardHeader>
                      <CardTitle className="text-lg">User</CardTitle>
                    </CardHeader>
                    <CardContent>
                      <p className="text-sm text-muted-foreground mb-4">
                        Utilisateur standard
                      </p>
                      <ul className="text-sm space-y-1">
                        <li>✓ Contacts</li>
                        <li>✓ Interactions</li>
                        <li>✓ Profil personnel</li>
                      </ul>
                    </CardContent>
                  </Card>
                </div>
              </div>
            </CardContent>
          </Card>
        </TabsContent>

        {/* System Tab */}
        <TabsContent value="system" className="space-y-4">
          <Card>
            <CardHeader>
              <CardTitle>Informations système</CardTitle>
              <CardDescription>État et configuration du système</CardDescription>
            </CardHeader>
            <CardContent>
              <div className="space-y-4">
                <div className="grid gap-4 md:grid-cols-2">
                  <div>
                    <Label>Version</Label>
                    <p className="text-2xl font-bold">v1.0.0</p>
                  </div>
                  <div>
                    <Label>Base de données</Label>
                    <p className="text-2xl font-bold">PostgreSQL</p>
                  </div>
                  <div>
                    <Label>Dernière sauvegarde</Label>
                    <p className="text-lg">{new Date().toLocaleString('fr-FR')}</p>
                  </div>
                  <div>
                    <Label>Espace utilisé</Label>
                    <p className="text-lg">245 MB / 10 GB</p>
                  </div>
                </div>

                <div className="pt-4 border-t">
                  <h4 className="font-semibold mb-4">Actions système</h4>
                  <div className="flex gap-2">
                    <Button variant="outline">
                      <Database className="h-4 w-4 mr-2" />
                      Backup maintenant
                    </Button>
                    <Button variant="outline">
                      <Activity className="h-4 w-4 mr-2" />
                      Voir les logs
                    </Button>
                    <Button variant="outline">
                      <BarChart3 className="h-4 w-4 mr-2" />
                      Exporter données
                    </Button>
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
