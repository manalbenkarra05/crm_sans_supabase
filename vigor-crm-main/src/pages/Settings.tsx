import React, { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Switch } from '@/components/ui/switch';
import { Textarea } from '@/components/ui/textarea';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { Separator } from '@/components/ui/separator';
import { Badge } from '@/components/ui/badge';
import { Settings, Bell, Shield, Database, Mail, Globe, Save, AlertTriangle, Plus } from 'lucide-react';
import { useToast } from '@/hooks/use-toast';
import api from '@/lib/api';
import { useEffect } from 'react';

export default function SettingsPage() {
  const [settings, setSettings] = useState({
    // General
    companyName: 'Mon Entreprise',
    timezone: 'Europe/Paris',
    language: 'fr',
    currency: 'EUR',
    
    // Notifications
    emailNotifications: true,
    pushNotifications: false,
    weeklyReports: true,
    
    // Security
    twoFactorAuth: false,
    sessionTimeout: '60',
    passwordPolicy: 'strong',
    
    // Email
    smtpServer: 'smtp.gmail.com',
    smtpPort: '587',
    smtpUser: '',
    smtpPassword: '',
    emailSignature: 'Cordialement,\nÉquipe CRM',
    
    // Database
    autoBackup: true,
    backupFrequency: 'daily',
    retentionPeriod: '30',
    
    // API
    apiEnabled: true,
    apiRateLimit: '1000'
  });

  const { toast } = useToast();
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);

  useEffect(() => {
    loadSettings();
  }, []);

  const loadSettings = async () => {
    try {
      setIsLoading(true);
      const response = await api.get('/api/settings');
      const data = response.data;
      
      setSettings({
        companyName: data.general?.companyName || 'Mon Entreprise',
        timezone: data.general?.timezone || 'Europe/Paris',
        language: data.general?.language || 'fr',
        currency: data.general?.currency || 'EUR',
        emailNotifications: data.notifications?.emailNotifications === 'true',
        pushNotifications: data.notifications?.pushNotifications === 'true',
        weeklyReports: data.notifications?.weeklyReports === 'true',
        twoFactorAuth: data.security?.twoFactorAuth === 'true',
        sessionTimeout: data.security?.sessionTimeout || '60',
        passwordPolicy: data.security?.passwordPolicy || 'strong',
        smtpServer: data.email?.smtpServer || 'smtp.gmail.com',
        smtpPort: data.email?.smtpPort || '587',
        smtpUser: data.email?.smtpUser || '',
        smtpPassword: data.email?.smtpPassword || '',
        emailSignature: data.email?.emailSignature || 'Cordialement,\nÉquipe CRM',
        autoBackup: data.database?.autoBackup === 'true',
        backupFrequency: data.database?.backupFrequency || 'daily',
        retentionPeriod: data.database?.retentionPeriod || '30',
        apiEnabled: data.api?.apiEnabled === 'true',
        apiRateLimit: data.api?.apiRateLimit || '1000'
      });
    } catch (error) {
      console.error('Error loading settings:', error);
      toast({
        title: "Erreur",
        description: "Impossible de charger les paramètres",
        variant: "destructive"
      });
    } finally {
      setIsLoading(false);
    }
  };

  const handleSettingChange = (key: string, value: any) => {
    setSettings(prev => ({ ...prev, [key]: value }));
  };

  const handleSave = async (section: string) => {
    try {
      setIsSaving(true);
      
      const categoryMap: Record<string, string> = {
        'general': 'general',
        'notifications': 'notifications',
        'security': 'security',
        'email': 'email',
        'database': 'database',
        'api': 'api'
      };

      const category = categoryMap[section] || section;
      const settingsToSave: Record<string, string> = {};

      if (section === 'general') {
        settingsToSave.companyName = settings.companyName;
        settingsToSave.timezone = settings.timezone;
        settingsToSave.language = settings.language;
        settingsToSave.currency = settings.currency;
      } else if (section === 'notifications') {
        settingsToSave.emailNotifications = settings.emailNotifications.toString();
        settingsToSave.pushNotifications = settings.pushNotifications.toString();
        settingsToSave.weeklyReports = settings.weeklyReports.toString();
      } else if (section === 'security') {
        settingsToSave.twoFactorAuth = settings.twoFactorAuth.toString();
        settingsToSave.sessionTimeout = settings.sessionTimeout;
        settingsToSave.passwordPolicy = settings.passwordPolicy;
      } else if (section === 'email') {
        settingsToSave.smtpServer = settings.smtpServer;
        settingsToSave.smtpPort = settings.smtpPort;
        settingsToSave.smtpUser = settings.smtpUser;
        settingsToSave.smtpPassword = settings.smtpPassword;
        settingsToSave.emailSignature = settings.emailSignature;
      } else if (section === 'database') {
        settingsToSave.autoBackup = settings.autoBackup.toString();
        settingsToSave.backupFrequency = settings.backupFrequency;
        settingsToSave.retentionPeriod = settings.retentionPeriod;
      } else if (section === 'api') {
        settingsToSave.apiEnabled = settings.apiEnabled.toString();
        settingsToSave.apiRateLimit = settings.apiRateLimit;
      }

      await api.put(`/api/settings/${category}`, settingsToSave);
      
      toast({
        title: "Paramètres sauvegardés",
        description: `Les paramètres ${section} ont été mis à jour avec succès.`
      });
    } catch (error) {
      console.error('Error saving settings:', error);
      toast({
        title: "Erreur",
        description: "Impossible de sauvegarder les paramètres",
        variant: "destructive"
      });
    } finally {
      setIsSaving(false);
    }
  };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-3xl font-bold text-foreground">Paramètres</h1>
        <p className="text-muted-foreground">Configurez votre système CRM</p>
      </div>

      <Tabs defaultValue="general" className="w-full">
        <TabsList className="grid w-full grid-cols-6">
          <TabsTrigger value="general">Général</TabsTrigger>
          <TabsTrigger value="notifications">Notifications</TabsTrigger>
          <TabsTrigger value="security">Sécurité</TabsTrigger>
          <TabsTrigger value="email">Email</TabsTrigger>
          <TabsTrigger value="database">Base de données</TabsTrigger>
          <TabsTrigger value="api">API</TabsTrigger>
        </TabsList>

        <TabsContent value="general" className="space-y-6">
          <Card>
            <CardHeader>
              <CardTitle className="flex items-center gap-2">
                <Settings className="h-5 w-5" />
                Configuration générale
              </CardTitle>
              <CardDescription>
                Paramètres de base de votre CRM
              </CardDescription>
            </CardHeader>
            <CardContent className="space-y-4">
              <div className="grid grid-cols-2 gap-4">
                <div>
                  <Label htmlFor="companyName">Nom de l'entreprise</Label>
                  <Input
                    id="companyName"
                    value={settings.companyName}
                    onChange={(e) => handleSettingChange('companyName', e.target.value)}
                  />
                </div>
                <div>
                  <Label htmlFor="timezone">Fuseau horaire</Label>
                  <Select
                    value={settings.timezone}
                    onValueChange={(value) => handleSettingChange('timezone', value)}
                  >
                    <SelectTrigger>
                      <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                      <SelectItem value="Europe/Paris">Europe/Paris</SelectItem>
                      <SelectItem value="Europe/London">Europe/London</SelectItem>
                      <SelectItem value="America/New_York">America/New_York</SelectItem>
                    </SelectContent>
                  </Select>
                </div>
                <div>
                  <Label htmlFor="language">Langue</Label>
                  <Select
                    value={settings.language}
                    onValueChange={(value) => handleSettingChange('language', value)}
                  >
                    <SelectTrigger>
                      <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                      <SelectItem value="fr">Français</SelectItem>
                      <SelectItem value="en">English</SelectItem>
                      <SelectItem value="es">Español</SelectItem>
                    </SelectContent>
                  </Select>
                </div>
                <div>
                  <Label htmlFor="currency">Devise</Label>
                  <Select
                    value={settings.currency}
                    onValueChange={(value) => handleSettingChange('currency', value)}
                  >
                    <SelectTrigger>
                      <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                      <SelectItem value="EUR">Euro (€)</SelectItem>
                      <SelectItem value="USD">Dollar ($)</SelectItem>
                      <SelectItem value="GBP">Livre (£)</SelectItem>
                    </SelectContent>
                  </Select>
                </div>
              </div>
              <Button onClick={() => handleSave('general')} disabled={isSaving || isLoading}>
                <Save className="h-4 w-4 mr-2" />
                {isSaving ? 'Sauvegarde...' : 'Sauvegarder'}
              </Button>
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="notifications" className="space-y-6">
          <Card>
            <CardHeader>
              <CardTitle className="flex items-center gap-2">
                <Bell className="h-5 w-5" />
                Paramètres de notification
              </CardTitle>
              <CardDescription>
                Gérez vos préférences de notification
              </CardDescription>
            </CardHeader>
            <CardContent className="space-y-4">
              <div className="space-y-4">
                <div className="flex items-center justify-between">
                  <div>
                    <Label htmlFor="emailNotifications">Notifications par email</Label>
                    <p className="text-sm text-muted-foreground">Recevoir les notifications importantes par email</p>
                  </div>
                  <Switch
                    id="emailNotifications"
                    checked={settings.emailNotifications}
                    onCheckedChange={(checked) => handleSettingChange('emailNotifications', checked)}
                  />
                </div>
                <Separator />
                <div className="flex items-center justify-between">
                  <div>
                    <Label htmlFor="pushNotifications">Notifications push</Label>
                    <p className="text-sm text-muted-foreground">Recevoir des notifications dans le navigateur</p>
                  </div>
                  <Switch
                    id="pushNotifications"
                    checked={settings.pushNotifications}
                    onCheckedChange={(checked) => handleSettingChange('pushNotifications', checked)}
                  />
                </div>
                <Separator />
                <div className="flex items-center justify-between">
                  <div>
                    <Label htmlFor="weeklyReports">Rapports hebdomadaires</Label>
                    <p className="text-sm text-muted-foreground">Recevoir un résumé hebdomadaire des activités</p>
                  </div>
                  <Switch
                    id="weeklyReports"
                    checked={settings.weeklyReports}
                    onCheckedChange={(checked) => handleSettingChange('weeklyReports', checked)}
                  />
                </div>
              </div>
              <Button onClick={() => handleSave('notifications')} disabled={isSaving || isLoading}>
                <Save className="h-4 w-4 mr-2" />
                {isSaving ? 'Sauvegarde...' : 'Sauvegarder'}
              </Button>
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="security" className="space-y-6">
          <Card>
            <CardHeader>
              <CardTitle className="flex items-center gap-2">
                <Shield className="h-5 w-5" />
                Paramètres de sécurité
              </CardTitle>
              <CardDescription>
                Configurez la sécurité de votre système
              </CardDescription>
            </CardHeader>
            <CardContent className="space-y-4">
              <div className="space-y-4">
                <div className="flex items-center justify-between">
                  <div>
                    <Label htmlFor="twoFactorAuth">Authentification à deux facteurs</Label>
                    <p className="text-sm text-muted-foreground">Ajouter une couche de sécurité supplémentaire</p>
                  </div>
                  <Switch
                    id="twoFactorAuth"
                    checked={settings.twoFactorAuth}
                    onCheckedChange={(checked) => handleSettingChange('twoFactorAuth', checked)}
                  />
                </div>
                <Separator />
                <div className="grid grid-cols-2 gap-4">
                  <div>
                    <Label htmlFor="sessionTimeout">Délai d'expiration de session (minutes)</Label>
                    <Input
                      id="sessionTimeout"
                      type="number"
                      value={settings.sessionTimeout}
                      onChange={(e) => handleSettingChange('sessionTimeout', e.target.value)}
                    />
                  </div>
                  <div>
                    <Label htmlFor="passwordPolicy">Politique de mot de passe</Label>
                    <Select
                      value={settings.passwordPolicy}
                      onValueChange={(value) => handleSettingChange('passwordPolicy', value)}
                    >
                      <SelectTrigger>
                        <SelectValue />
                      </SelectTrigger>
                      <SelectContent>
                        <SelectItem value="basic">Basique</SelectItem>
                        <SelectItem value="strong">Fort</SelectItem>
                        <SelectItem value="enterprise">Entreprise</SelectItem>
                      </SelectContent>
                    </Select>
                  </div>
                </div>
              </div>
              <Button onClick={() => handleSave('security')} disabled={isSaving || isLoading}>
                <Save className="h-4 w-4 mr-2" />
                {isSaving ? 'Sauvegarde...' : 'Sauvegarder'}
              </Button>
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="email" className="space-y-6">
          <Card>
            <CardHeader>
              <CardTitle className="flex items-center gap-2">
                <Mail className="h-5 w-5" />
                Configuration email
              </CardTitle>
              <CardDescription>
                Paramètres pour l'envoi d'emails
              </CardDescription>
            </CardHeader>
            <CardContent className="space-y-4">
              <div className="grid grid-cols-2 gap-4">
                <div>
                  <Label htmlFor="smtpServer">Serveur SMTP</Label>
                  <Input
                    id="smtpServer"
                    value={settings.smtpServer}
                    onChange={(e) => handleSettingChange('smtpServer', e.target.value)}
                  />
                </div>
                <div>
                  <Label htmlFor="smtpPort">Port SMTP</Label>
                  <Input
                    id="smtpPort"
                    value={settings.smtpPort}
                    onChange={(e) => handleSettingChange('smtpPort', e.target.value)}
                  />
                </div>
                <div>
                  <Label htmlFor="smtpUser">Utilisateur SMTP</Label>
                  <Input
                    id="smtpUser"
                    value={settings.smtpUser}
                    onChange={(e) => handleSettingChange('smtpUser', e.target.value)}
                  />
                </div>
                <div>
                  <Label htmlFor="smtpPassword">Mot de passe SMTP</Label>
                  <Input
                    id="smtpPassword"
                    type="password"
                    value={settings.smtpPassword}
                    onChange={(e) => handleSettingChange('smtpPassword', e.target.value)}
                  />
                </div>
              </div>
              <div>
                <Label htmlFor="emailSignature">Signature email</Label>
                <Textarea
                  id="emailSignature"
                  value={settings.emailSignature}
                  onChange={(e) => handleSettingChange('emailSignature', e.target.value)}
                  rows={4}
                />
              </div>
              <Button onClick={() => handleSave('email')} disabled={isSaving || isLoading}>
                <Save className="h-4 w-4 mr-2" />
                {isSaving ? 'Sauvegarde...' : 'Sauvegarder'}
              </Button>
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="database" className="space-y-6">
          <Card>
            <CardHeader>
              <CardTitle className="flex items-center gap-2">
                <Database className="h-5 w-5" />
                Gestion de la base de données
              </CardTitle>
              <CardDescription>
                Paramètres de sauvegarde et maintenance
              </CardDescription>
            </CardHeader>
            <CardContent className="space-y-4">
              <div className="space-y-4">
                <div className="flex items-center justify-between">
                  <div>
                    <Label htmlFor="autoBackup">Sauvegarde automatique</Label>
                    <p className="text-sm text-muted-foreground">Effectuer des sauvegardes automatiques</p>
                  </div>
                  <Switch
                    id="autoBackup"
                    checked={settings.autoBackup}
                    onCheckedChange={(checked) => handleSettingChange('autoBackup', checked)}
                  />
                </div>
                <div className="grid grid-cols-2 gap-4">
                  <div>
                    <Label htmlFor="backupFrequency">Fréquence de sauvegarde</Label>
                    <Select
                      value={settings.backupFrequency}
                      onValueChange={(value) => handleSettingChange('backupFrequency', value)}
                    >
                      <SelectTrigger>
                        <SelectValue />
                      </SelectTrigger>
                      <SelectContent>
                        <SelectItem value="hourly">Toutes les heures</SelectItem>
                        <SelectItem value="daily">Quotidienne</SelectItem>
                        <SelectItem value="weekly">Hebdomadaire</SelectItem>
                      </SelectContent>
                    </Select>
                  </div>
                  <div>
                    <Label htmlFor="retentionPeriod">Période de rétention (jours)</Label>
                    <Input
                      id="retentionPeriod"
                      type="number"
                      value={settings.retentionPeriod}
                      onChange={(e) => handleSettingChange('retentionPeriod', e.target.value)}
                    />
                  </div>
                </div>
              </div>
              <Separator />
              <div className="bg-destructive/10 p-4 rounded-lg">
                <div className="flex items-center gap-2 mb-2">
                  <AlertTriangle className="h-5 w-5 text-destructive" />
                  <h4 className="font-medium text-destructive">Zone de danger</h4>
                </div>
                <p className="text-sm text-muted-foreground mb-4">
                  Actions irréversibles qui peuvent affecter vos données
                </p>
                <div className="flex gap-2">
                  <Button variant="destructive" size="sm">
                    Nettoyer les logs
                  </Button>
                  <Button variant="destructive" size="sm">
                    Réinitialiser les paramètres
                  </Button>
                </div>
              </div>
              <Button onClick={() => handleSave('database')} disabled={isSaving || isLoading}>
                <Save className="h-4 w-4 mr-2" />
                {isSaving ? 'Sauvegarde...' : 'Sauvegarder'}
              </Button>
            </CardContent>
          </Card>
        </TabsContent>

        <TabsContent value="api" className="space-y-6">
          <Card>
            <CardHeader>
              <CardTitle className="flex items-center gap-2">
                <Globe className="h-5 w-5" />
                Configuration API
              </CardTitle>
              <CardDescription>
                Gérez l'accès à l'API de votre CRM
              </CardDescription>
            </CardHeader>
            <CardContent className="space-y-4">
              <div className="space-y-4">
                <div className="flex items-center justify-between">
                  <div>
                    <Label htmlFor="apiEnabled">API activée</Label>
                    <p className="text-sm text-muted-foreground">Permettre l'accès aux API externes</p>
                  </div>
                  <Switch
                    id="apiEnabled"
                    checked={settings.apiEnabled}
                    onCheckedChange={(checked) => handleSettingChange('apiEnabled', checked)}
                  />
                </div>
                <div>
                  <Label htmlFor="apiRateLimit">Limite de taux (requêtes/heure)</Label>
                  <Input
                    id="apiRateLimit"
                    type="number"
                    value={settings.apiRateLimit}
                    onChange={(e) => handleSettingChange('apiRateLimit', e.target.value)}
                  />
                </div>
              </div>
              <Separator />
              <div>
                <h4 className="font-medium mb-2">Clés API actives</h4>
                <div className="space-y-2">
                  <div className="flex items-center justify-between p-3 border rounded-lg">
                    <div>
                      <p className="font-medium">Clé principale</p>
                      <p className="text-sm text-muted-foreground">Créée le 15/01/2024</p>
                    </div>
                    <div className="flex items-center gap-2">
                      <Badge>Active</Badge>
                      <Button variant="outline" size="sm">Révoquer</Button>
                    </div>
                  </div>
                </div>
                <Button variant="outline" className="mt-2">
                  <Plus className="h-4 w-4 mr-2" />
                  Générer nouvelle clé
                </Button>
              </div>
              <Button onClick={() => handleSave('api')} disabled={isSaving || isLoading}>
                <Save className="h-4 w-4 mr-2" />
                {isSaving ? 'Sauvegarde...' : 'Sauvegarder'}
              </Button>
            </CardContent>
          </Card>
        </TabsContent>
      </Tabs>
    </div>
  );
}