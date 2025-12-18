import React, { useEffect, useState } from 'react';
import { useAuth } from '@/contexts/AuthContext';
import { Card, CardHeader, CardTitle, CardDescription, CardContent } from '@/components/ui/card';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Avatar, AvatarFallback } from '@/components/ui/avatar';
import { Separator } from '@/components/ui/separator';
import { Mail, Phone, User, Shield, Activity as ActivityIcon, Save } from 'lucide-react';
import api from '@/lib/api';
import { useToast } from '@/hooks/use-toast';

export default function ProfilePage() {
  const { user } = useAuth();
  const { toast } = useToast();

  interface Profile {
    id: string;
    email: string;
    firstName: string | null;
    lastName: string | null;
    phone: string | null;
    jobTitle: string | null;
    bio: string | null;
    defaultHomeView: string | null;
    crmFocus: string | null;
    roles: string[];
  }

  const [profile, setProfile] = useState<Profile | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);

  const loadProfile = async () => {
    try {
      setLoading(true);
      const res = await api.get<Profile>('/profile');
      setProfile(res.data);
    } catch (error) {
      console.error('Error loading profile', error);
      toast({
        title: 'Erreur',
        description: 'Impossible de charger votre profil',
        variant: 'destructive',
      });
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadProfile();
  }, []);

  const initials = user?.name
    ? user.name.split(' ').map((n: string) => n[0]).join('').slice(0, 3).toUpperCase()
    : 'U';

  const handleChange = (key: keyof Profile, value: string | null) => {
    if (!profile) return;
    setProfile({ ...profile, [key]: value });
  };

  const handleSave = async () => {
    if (!profile) return;

    setSaving(true);
    try {
      const payload = {
        firstName: profile.firstName,
        lastName: profile.lastName,
        phone: profile.phone,
        jobTitle: profile.jobTitle,
        bio: profile.bio,
        defaultHomeView: profile.defaultHomeView,
        crmFocus: profile.crmFocus,
      };

      await api.put('/profile', payload);
      toast({
        title: 'Profil mis à jour',
        description: 'Vos informations ont été enregistrées.',
      });
    } catch (error: any) {
      console.error('Error saving profile', error);
      toast({
        title: 'Erreur',
        description: 'Impossible de sauvegarder votre profil',
        variant: 'destructive',
      });
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-3xl font-bold text-foreground">Profil</h1>
          <p className="text-muted-foreground">
            Gérez vos informations personnelles et vos préférences utilisateur
          </p>
        </div>
      </div>

      <div className="grid gap-6 md:grid-cols-[320px,1fr]">
        {/* Colonne gauche : résumé utilisateur */}
        <Card className="shadow-soft border-0 bg-gradient-card">
          <CardHeader className="flex flex-col items-center text-center gap-3">
            <Avatar className="w-20 h-20 ring-2 ring-primary/20">
              <AvatarFallback className="bg-gradient-primary text-primary-foreground text-xl">
                {initials}
              </AvatarFallback>
            </Avatar>
            <div>
              <CardTitle className="text-xl flex items-center justify-center gap-2">
                <User className="w-4 h-4 text-primary" />
                {user?.name}
              </CardTitle>
              <CardDescription>
                {user?.role === 'admin' ? 'Administrateur du CRM' : 'Utilisateur du CRM'}
              </CardDescription>
            </div>
            <div className="flex flex-wrap justify-center gap-2 mt-2">
              <Badge variant="outline" className="border-primary/30 text-primary flex items-center gap-1">
                <Mail className="w-3 h-3" />
                {profile?.email ?? user?.email ?? 'Email non renseigné'}
              </Badge>
              <Badge variant="outline" className="border-secondary/40 text-secondary-foreground flex items-center gap-1">
                <Shield className="w-3 h-3" />
                Rôle : {user?.role ?? 'n/a'}
              </Badge>
            </div>
          </CardHeader>
          <CardContent className="space-y-4 text-sm text-muted-foreground">
            <div className="flex items-center gap-2">
              <ActivityIcon className="w-4 h-4 text-primary" />
              <span>Dernière activité récente non suivie (maquette)</span>
            </div>
            <Separator />
            <p>
              Ces informations sont utilisées pour personnaliser votre expérience dans le CRM : attribution des
              rappels, interactions, et rapports.
            </p>
          </CardContent>
        </Card>

        {/* Colonne droite : informations éditables (maquette locale) */}
        <div className="space-y-6">
          <Card>
            <CardHeader>
              <CardTitle>Informations personnelles</CardTitle>
              <CardDescription>
                Ces informations sont synchronisées avec votre compte utilisateur CRM.
              </CardDescription>
            </CardHeader>
            <CardContent className="space-y-4">
              <div className="grid md:grid-cols-2 gap-4">
                <div>
                  <Label htmlFor="fullName">Nom complet</Label>
                  <Input
                    id="fullName"
                    value={`${profile?.firstName ?? ''} ${profile?.lastName ?? ''}`.trim() || user?.name || ''}
                    disabled
                  />
                </div>
                <div>
                  <Label htmlFor="email">Email</Label>
                  <Input id="email" type="email" value={profile?.email ?? user?.email ?? ''} disabled />
                </div>
                <div>
                  <Label htmlFor="phone">Téléphone</Label>
                  <div className="flex gap-2">
                    <span className="inline-flex items-center justify-center rounded-md bg-muted px-2 text-xs text-muted-foreground">
                      <Phone className="w-3 h-3 mr-1" />
                      +213
                    </span>
                    <Input
                      id="phone"
                      placeholder="Numéro de téléphone"
                      value={profile?.phone ?? ''}
                      onChange={(e) => handleChange('phone', e.target.value || null)}
                    />
                  </div>
                </div>
                <div>
                  <Label htmlFor="jobTitle">Poste</Label>
                  <Input
                    id="jobTitle"
                    placeholder="Ex : Commercial, Responsable client..."
                    value={profile?.jobTitle ?? ''}
                    onChange={(e) => handleChange('jobTitle', e.target.value || null)}
                  />
                </div>
              </div>
              <div>
                <Label htmlFor="bio">Note interne</Label>
                <Textarea
                  id="bio"
                  placeholder="Quelques notes sur votre rôle, vos objectifs, ou vos comptes clés..."
                  rows={4}
                  value={profile?.bio ?? ''}
                  onChange={(e) => handleChange('bio', e.target.value || null)}
                />
              </div>
              <Button className="mt-2" onClick={handleSave} disabled={saving || !profile || loading}>
                <Save className="w-4 h-4 mr-2" />
                {saving ? 'Sauvegarde...' : 'Sauvegarder'}
              </Button>
            </CardContent>
          </Card>

          <Card>
            <CardHeader>
              <CardTitle>Préférences CRM</CardTitle>
              <CardDescription>
                Personnalisez votre expérience pour mieux suivre vos clients et opportunités.
              </CardDescription>
            </CardHeader>
            <CardContent className="space-y-4 text-sm">
              <p className="text-muted-foreground">
                Cette section pourra accueillir des préférences telles que : vue par défaut (pipeline, rappels),
                notifications spécifiques, et filtres rapides.
              </p>
              <div className="grid md:grid-cols-2 gap-4">
                <div>
                  <Label>Vue d'accueil préférée</Label>
                  <div className="mt-1 flex flex-wrap gap-2">
                    {['dashboard', 'pipeline', 'reminders'].map((v) => (
                      <Badge
                        key={v}
                        variant={profile?.defaultHomeView === v ? 'default' : 'outline'}
                        className="cursor-pointer"
                        onClick={() => handleChange('defaultHomeView', v)}
                      >
                        {v === 'dashboard' && 'Vue générale'}
                        {v === 'pipeline' && 'Pipeline'}
                        {v === 'reminders' && 'Rappels'}
                      </Badge>
                    ))}
                  </div>
                </div>
                <div>
                  <Label>Focus CRM</Label>
                  <div className="mt-1 flex flex-wrap gap-2">
                    {[
                      ['prospection', 'Prospection'],
                      ['suivi_client', 'Suivi client'],
                      ['support', 'Support'],
                    ].map(([value, label]) => (
                      <Badge
                        key={value}
                        variant={profile?.crmFocus === value ? 'default' : 'outline'}
                        className="cursor-pointer"
                        onClick={() => handleChange('crmFocus', value)}
                      >
                        {label}
                      </Badge>
                    ))}
                  </div>
                </div>
              </div>
            </CardContent>
          </Card>
        </div>
      </div>
    </div>
  );
}
