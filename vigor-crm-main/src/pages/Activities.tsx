import React, { useState, useEffect, useCallback } from 'react';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Input } from '@/components/ui/input';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Activity, Search, ArrowRight, User, Calendar } from 'lucide-react';
import { useToast } from '@/hooks/use-toast';
import api from '@/lib/api';

interface ActivityMetadata {
  old_status?: string;
  new_status?: string;
  [key: string]: unknown;
}

interface ActivityLog {
  id: string;
  user_id: string;
  action_type: string;
  description: string;
  metadata: ActivityMetadata | null;
  created_at: string;
}

interface ActivityLogDto {
  id: string;
  userId: string;
  action: string;
  entity: string;
  entityId?: string;
  occurredAt: string;
  metadataJson?: string | null;
}

export default function Activities() {
  const [activities, setActivities] = useState<ActivityLog[]>([]);
  const [filteredActivities, setFilteredActivities] = useState<ActivityLog[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [searchTerm, setSearchTerm] = useState('');
  const [filterType, setFilterType] = useState('all');
  const { toast } = useToast();

  const loadActivities = useCallback(async () => {
    try {
      setIsLoading(true);
      const response = await api.get<ActivityLogDto[]>('/activity', {
        params: { limit: 100 }
      });

      const normalized = (response.data || []).map<ActivityLog>((item) => ({
        id: item.id,
        user_id: item.userId,
        action_type: item.action,
        description: `${item.entity} • ${item.action}`,
        metadata: parseMetadata(item.metadataJson),
        created_at: item.occurredAt,
        user: undefined
      }));

      setActivities(normalized);
    } catch (error) {
      console.error('Error loading activities:', error);
      toast({
        title: "Erreur",
        description: "Impossible de charger les activités",
        variant: "destructive"
      });
    } finally {
      setIsLoading(false);
    }
  }, [toast]);

  useEffect(() => {
    loadActivities();
  }, [loadActivities]);

  const parseMetadata = (metadataJson?: string | null): ActivityMetadata | null => {
    if (!metadataJson) return null;
    try {
      return JSON.parse(metadataJson) as ActivityMetadata;
    } catch {
      return null;
    }
  };
  const filterActivities = useCallback(() => {
    let filtered = activities;

    if (searchTerm) {
      const needle = searchTerm.toLowerCase();
      filtered = filtered.filter(activity =>
        activity.description?.toLowerCase().includes(needle) ||
        activity.user_id.toLowerCase().includes(needle)
      );
    }

    if (filterType !== 'all') {
      filtered = filtered.filter(activity => activity.action_type === filterType);
    }

    return filtered;
  }, [activities, searchTerm, filterType]);

  useEffect(() => {
    setFilteredActivities(filterActivities());
  }, [filterActivities]);

  const getActionIcon = (actionType: string) => {
    switch (actionType) {
      case 'workflow_change':
        return <ArrowRight className="h-4 w-4" />;
      default:
        return <Activity className="h-4 w-4" />;
    }
  };

  const getActionColor = (actionType: string) => {
    switch (actionType) {
      case 'workflow_change':
        return 'bg-blue-100 text-blue-800';
      default:
        return 'bg-gray-100 text-gray-800';
    }
  };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-3xl font-bold text-foreground">Journal d'activités</h1>
        <p className="text-muted-foreground">Suivez toutes les actions dans le CRM</p>
      </div>

      {/* Filters */}
      <div className="flex gap-4 items-center">
        <div className="flex-1 relative">
          <Search className="absolute left-3 top-1/2 transform -translate-y-1/2 text-muted-foreground h-4 w-4" />
          <Input
            placeholder="Rechercher une activité..."
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            className="pl-10"
          />
        </div>
        <Select value={filterType} onValueChange={setFilterType}>
          <SelectTrigger className="w-48">
            <SelectValue placeholder="Type d'action" />
          </SelectTrigger>
          <SelectContent>
            <SelectItem value="all">Tous les types</SelectItem>
            <SelectItem value="workflow_change">Changement de statut</SelectItem>
          </SelectContent>
        </Select>
      </div>

      {/* Activities List */}
      <div className="space-y-3">
        {isLoading ? (
          <Card>
            <CardContent className="flex items-center justify-center h-32">
              <div className="animate-pulse text-muted-foreground">Chargement...</div>
            </CardContent>
          </Card>
        ) : filteredActivities.length === 0 ? (
          <Card>
            <CardContent className="flex flex-col items-center justify-center h-32 text-center">
              <Activity className="h-12 w-12 text-muted-foreground mb-2" />
              <p className="text-muted-foreground">Aucune activité trouvée</p>
            </CardContent>
          </Card>
        ) : (
          filteredActivities.map((activity) => (
            <Card key={activity.id} className="hover:shadow-sm transition-shadow">
              <CardContent className="p-4">
                <div className="flex items-start gap-4">
                  <div className={`p-2 rounded-lg ${getActionColor(activity.action_type)}`}>
                    {getActionIcon(activity.action_type)}
                  </div>
                  
                  <div className="flex-1 min-w-0">
                    <div className="flex items-center gap-2 mb-1">
                      <Badge variant="outline" className="text-xs">
                        {activity.action_type}
                      </Badge>
                      <span className="text-xs text-muted-foreground truncate">
                        → {activity.description}
                      </span>
                    </div>
                    
                    <p className="text-sm text-foreground mb-2">
                      {activity.description}
                    </p>
                    
                    <div className="flex items-center gap-4 text-xs text-muted-foreground">
                      <div className="flex items-center gap-1">
                        <User className="h-3 w-3" />
                        <span>
                          Utilisateur {activity.user_id.slice(0, 8)}
                        </span>
                      </div>
                      <div className="flex items-center gap-1">
                        <Calendar className="h-3 w-3" />
                        <span>
                          {new Date(activity.created_at).toLocaleString('fr-FR', {
                            day: '2-digit',
                            month: '2-digit',
                            year: 'numeric',
                            hour: '2-digit',
                            minute: '2-digit'
                          })}
                        </span>
                      </div>
                    </div>

                    {/* Metadata details */}
                    {activity.metadata && (
                      <div className="mt-2 p-2 bg-muted/50 rounded text-xs">
                        {activity.metadata.old_status && activity.metadata.new_status && (
                          <div className="flex items-center gap-2">
                            <Badge variant="outline">{activity.metadata.old_status}</Badge>
                            <ArrowRight className="h-3 w-3" />
                            <Badge variant="outline">{activity.metadata.new_status}</Badge>
                          </div>
                        )}
                      </div>
                    )}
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