import React from 'react';
import { useQuery } from '@tanstack/react-query';
import { useAuth } from '@/contexts/AuthContext';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import api from '@/lib/api';
import { 
  Users, 
  MessageSquare, 
  Target, 
  TrendingUp, 
  Calendar,
  Phone,
  Mail,
  CheckCircle,
  Loader2
} from 'lucide-react';

const StatCard = ({ title, value, change, icon: Icon, color = "primary" }: {
  title: string;
  value: string;
  change: string;
  icon: any;
  color?: string;
}) => (
  <Card className="shadow-soft border-0 bg-gradient-card">
    <CardHeader className="flex flex-row items-center justify-between space-y-0 pb-2">
      <CardTitle className="text-sm font-medium text-muted-foreground">{title}</CardTitle>
      <div className={`p-2 rounded-lg bg-${color}/10`}>
        <Icon className={`w-4 h-4 text-${color}`} />
      </div>
    </CardHeader>
    <CardContent>
      <div className="text-2xl font-bold">{value}</div>
      <p className="text-xs text-muted-foreground">
        <span className="text-success">↗ {change}</span> vs mois précédent
      </p>
    </CardContent>
  </Card>
);

interface DashboardStats {
  totalContacts: number;
  contactsChange: number;
  totalInteractions: number;
  interactionsChange: number;
  totalDeals: number;
  dealsChange: number;
  conversionRate: number;
}

interface RecentActivity {
  id: string;
  action: string;
  entity: string;
  entityId: string;
  userName: string;
  occurredAt: string;
  title?: string | null;
  description?: string | null;
}

const Dashboard = () => {
  const { user } = useAuth();

  // Fetch dashboard stats
  const { data: stats, isLoading: statsLoading } = useQuery<DashboardStats>({
    queryKey: ['dashboard', 'stats'],
    queryFn: async () => {
      const res = await api.get('/api/dashboard/stats');
      return res.data;
    },
    refetchInterval: 30000, // Refetch every 30 seconds
  });

  // Fetch recent activities
  const { data: activities, isLoading: activitiesLoading } = useQuery<RecentActivity[]>({
    queryKey: ['dashboard', 'activities'],
    queryFn: async () => {
      const res = await api.get('/api/dashboard/activities?limit=10');
      return res.data;
    },
    refetchInterval: 30000,
  });

  const formatNumber = (num: number) => {
    return new Intl.NumberFormat('fr-FR').format(num);
  };

  const formatChange = (change: number) => {
    const sign = change >= 0 ? '+' : '';
    return `${sign}${change.toFixed(1)}%`;
  };

  const formatTimeAgo = (dateString: string) => {
    const date = new Date(dateString);
    const now = new Date();
    const diffInSeconds = Math.floor((now.getTime() - date.getTime()) / 1000);
    
    if (diffInSeconds < 60) return 'Il y a quelques secondes';
    if (diffInSeconds < 3600) return `Il y a ${Math.floor(diffInSeconds / 60)} min`;
    if (diffInSeconds < 86400) return `Il y a ${Math.floor(diffInSeconds / 3600)}h`;
    if (diffInSeconds < 604800) return `Il y a ${Math.floor(diffInSeconds / 86400)}j`;
    return date.toLocaleDateString('fr-FR');
  };

  const getActivityIcon = (entity: string, action: string) => {
    if (entity === 'interaction') {
      if (action.includes('call') || action.includes('phone')) return Phone;
      if (action.includes('email') || action.includes('mail')) return Mail;
      return MessageSquare;
    }
    if (entity === 'deal' || entity === 'opportunity') {
      if (action.includes('won') || action.includes('closed')) return CheckCircle;
      return Target;
    }
    if (entity === 'reminder' || action.includes('meeting')) return Calendar;
    return MessageSquare;
  };

  const getActivityColor = (entity: string, action: string) => {
    if (action.includes('won') || action.includes('completed')) {
      return { bg: "bg-success/10", icon: "text-success" };
    }
    if (entity === 'interaction' && (action.includes('call') || action.includes('phone'))) {
      return { bg: "bg-info/10", icon: "text-info" };
    }
    if (entity === 'interaction' && (action.includes('email') || action.includes('mail'))) {
      return { bg: "bg-accent/10", icon: "text-accent" };
    }
    if (entity === 'reminder' || action.includes('meeting')) {
      return { bg: "bg-warning/10", icon: "text-warning" };
    }
    return { bg: "bg-primary/10", icon: "text-primary" };
  };

  const getActivityTitle = (activity: RecentActivity) => {
    // Si on a un titre spécifique, l'utiliser
    if (activity.title) {
      return activity.title;
    }
    
    const actionMap: Record<string, string> = {
      'created': 'Créé',
      'updated': 'Modifié',
      'deleted': 'Supprimé',
      'completed': 'Terminé',
      'won': 'Gagné',
      'closed': 'Fermé',
    };
    
    const entityMap: Record<string, string> = {
      'interaction': 'Interaction',
      'deal': 'Opportunité',
      'contact': 'Contact',
      'reminder': 'Rappel',
      'note': 'Note',
    };

    const action = actionMap[activity.action] || activity.action;
    const entity = entityMap[activity.entity] || activity.entity;
    
    return `${entity} ${action}`;
  };

  const getActivityDescription = (activity: RecentActivity) => {
    // Si on a une description spécifique, l'utiliser
    if (activity.description) {
      return activity.description;
    }
    return `Par ${activity.userName}`;
  };

  // Build stats array
  const adminStats = stats ? [
    { 
      title: "Total Contacts", 
      value: formatNumber(stats.totalContacts), 
      change: formatChange(stats.contactsChange), 
      icon: Users, 
      color: "primary" 
    },
    { 
      title: "Interactions", 
      value: formatNumber(stats.totalInteractions), 
      change: formatChange(stats.interactionsChange), 
      icon: MessageSquare, 
      color: "info" 
    },
    { 
      title: "Opportunités", 
      value: formatNumber(stats.totalDeals), 
      change: formatChange(stats.dealsChange), 
      icon: Target, 
      color: "success" 
    },
    { 
      title: "Taux de conversion", 
      value: `${stats.conversionRate.toFixed(1)}%`, 
      change: formatChange(0), 
      icon: TrendingUp, 
      color: "accent" 
    },
  ] : [];

  const userStats = stats ? [
    { 
      title: "Mes Contacts", 
      value: formatNumber(stats.totalContacts), 
      change: formatChange(stats.contactsChange), 
      icon: Users, 
      color: "primary" 
    },
    { 
      title: "Mes Interactions", 
      value: formatNumber(stats.totalInteractions), 
      change: formatChange(stats.interactionsChange), 
      icon: MessageSquare, 
      color: "info" 
    },
    { 
      title: "Mes Opportunités", 
      value: formatNumber(stats.totalDeals), 
      change: formatChange(stats.dealsChange), 
      icon: Target, 
      color: "success" 
    },
  ] : [];

  const displayStats = user?.role === 'admin' ? adminStats : userStats;

  return (
    <div className="space-y-6">
      {/* Header */}
      <div>
        <h1 className="text-3xl font-bold">Vue générale</h1>
        <p className="text-muted-foreground">
          {user?.role === 'admin' ? 'Vue d\'ensemble administrative du CRM' : 'Vue d\'ensemble de votre activité'}
        </p>
      </div>

      {/* Stats Cards */}
      <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-4">
        {statsLoading ? (
          <div className="col-span-4 flex items-center justify-center py-8">
            <Loader2 className="w-6 h-6 animate-spin text-primary" />
          </div>
        ) : (
          displayStats.map((stat, index) => (
            <StatCard key={index} {...stat} />
          ))
        )}
      </div>

      <div className="grid gap-6 md:grid-cols-2">
        {/* Recent Activities */}
        <Card className="shadow-soft border-0 bg-gradient-card">
          <CardHeader>
            <CardTitle className="flex items-center gap-2">
              <MessageSquare className="w-5 h-5 text-primary" />
              Activités récentes
            </CardTitle>
            <CardDescription>
              Vos dernières interactions et actions
            </CardDescription>
          </CardHeader>
          <CardContent className="space-y-2">
            {activitiesLoading ? (
              <div className="flex items-center justify-center py-8">
                <Loader2 className="w-6 h-6 animate-spin text-primary" />
              </div>
            ) : activities && activities.length > 0 ? (
              activities.map((activity) => {
                const Icon = getActivityIcon(activity.entity, activity.action);
                const colors = getActivityColor(activity.entity, activity.action);
                return (
                  <div key={activity.id} className="flex items-center gap-3 p-3 rounded-lg hover:bg-secondary/50 transition-colors">
                    <div className={`p-2 rounded-full ${colors.bg}`}>
                      <Icon className={`w-4 h-4 ${colors.icon}`} />
                    </div>
                    <div className="flex-1">
                      <p className="text-sm font-medium">{getActivityTitle(activity)}</p>
                      <p className="text-xs text-muted-foreground">{getActivityDescription(activity)}</p>
                    </div>
                    <div className="text-xs text-muted-foreground">{formatTimeAgo(activity.occurredAt)}</div>
                  </div>
                );
              })
            ) : (
              <p className="text-sm text-muted-foreground text-center py-4">Aucune activité récente</p>
            )}
          </CardContent>
        </Card>

        {/* Performance Chart */}
        <Card className="shadow-soft border-0 bg-gradient-card">
          <CardHeader>
            <CardTitle className="flex items-center gap-2">
              <TrendingUp className="w-5 h-5 text-success" />
              Performance mensuelle
            </CardTitle>
            <CardDescription>
              Évolution des indicateurs clés
            </CardDescription>
          </CardHeader>
          <CardContent>
            <div className="space-y-2">
              <div className="flex justify-between text-sm">
                <span>Contacts ajoutés</span>
                <span className="font-medium">+15%</span>
              </div>
              <div className="flex justify-between text-sm">
                <span>Interactions</span>
                <span className="font-medium">+23%</span>
              </div>
              <div className="flex justify-between text-sm">
                <span>Opportunités créées</span>
                <span className="font-medium">+8%</span>
              </div>
              <div className="flex justify-between text-sm">
                <span>Taux de conversion</span>
                <span className="font-medium">3.2%</span>
              </div>
            </div>
          </CardContent>
        </Card>
      </div>

      {/* Role-specific content */}
      {user?.role === 'admin' && (
        <Card className="shadow-soft border-0 bg-gradient-card">
          <CardHeader>
            <CardTitle className="flex items-center gap-2">
              <TrendingUp className="w-5 h-5 text-accent" />
              Espace administrateur
            </CardTitle>
            <CardDescription>
              Outils et statistiques réservés aux administrateurs
            </CardDescription>
          </CardHeader>
          <CardContent>
            <div className="flex flex-wrap gap-2">
              <Badge variant="outline" className="border-primary/20 text-primary">
                Gestion des utilisateurs
              </Badge>
              <Badge variant="outline" className="border-info/20 text-info">
                Rapports avancés
              </Badge>
              <Badge variant="outline" className="border-success/20 text-success">
                Configuration système
              </Badge>
              <Badge variant="outline" className="border-accent/20 text-accent">
                Exports de données
              </Badge>
            </div>
          </CardContent>
        </Card>
      )}
    </div>
  );
};

export default Dashboard;