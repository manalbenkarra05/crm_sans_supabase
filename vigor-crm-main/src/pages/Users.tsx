import React, { useState, useEffect } from 'react';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Avatar, AvatarFallback } from '@/components/ui/avatar';
import { Badge } from '@/components/ui/badge';
import { Dialog, DialogContent, DialogHeader, DialogTitle, DialogTrigger, DialogDescription, DialogFooter } from '@/components/ui/dialog';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs';
import { User, Plus, Search, Edit, Trash2, MessageSquare, Phone, Mail, Calendar, UserPlus } from 'lucide-react';
import { useToast } from '@/hooks/use-toast';
import { contactsService, Contact } from '@/services/crmService';
import api from '@/lib/api';

interface UserData {
  id: string;
  name: string;
  email: string;
  role: 'admin' | 'user';
  status: 'active' | 'inactive';
  lastLogin: string;
  interactions: number;
  opportunities: number;
  contacts: number;
}

interface UserInteraction {
  id: string;
  type: 'call' | 'email' | 'meeting';
  title: string;
  date: string;
  status: 'completed' | 'pending';
}

const mockUsers: UserData[] = [
  {
    id: '1',
    name: 'Marie Martin',
    email: 'marie.martin@crm.com',
    role: 'admin',
    status: 'active',
    lastLogin: '2024-01-15 16:30',
    interactions: 45,
    opportunities: 12,
    contacts: 89
  },
  {
    id: '2',
    name: 'Jean Dupont',
    email: 'jean.dupont@crm.com',
    role: 'user',
    status: 'active',
    lastLogin: '2024-01-15 14:20',
    interactions: 32,
    opportunities: 8,
    contacts: 56
  },
  {
    id: '3',
    name: 'Pierre Durand',
    email: 'pierre.durand@crm.com',
    role: 'user',
    status: 'active',
    lastLogin: '2024-01-15 12:45',
    interactions: 28,
    opportunities: 5,
    contacts: 43
  },
  {
    id: '4',
    name: 'Sophie Leroy',
    email: 'sophie.leroy@crm.com',
    role: 'user',
    status: 'inactive',
    lastLogin: '2024-01-10 09:15',
    interactions: 15,
    opportunities: 3,
    contacts: 25
  }
];

const mockUserInteractions: { [userId: string]: UserInteraction[] } = {
  '1': [
    {
      id: '1',
      type: 'meeting',
      title: 'Réunion équipe commerciale',
      date: '2024-01-15 16:00',
      status: 'completed'
    },
    {
      id: '2',
      type: 'call',
      title: 'Appel prospect TechCorp',
      date: '2024-01-15 14:30',
      status: 'completed'
    },
    {
      id: '3',
      type: 'email',
      title: 'Suivi proposition',
      date: '2024-01-16 10:00',
      status: 'pending'
    }
  ],
  '2': [
    {
      id: '4',
      type: 'call',
      title: 'Support client ABC',
      date: '2024-01-15 15:45',
      status: 'completed'
    },
    {
      id: '5',
      type: 'email',
      title: 'Ticket résolution',
      date: '2024-01-15 12:20',
      status: 'completed'
    }
  ]
};

export default function Users() {
  const [users, setUsers] = useState<Contact[]>([]);
  const [selectedUser, setSelectedUser] = useState<Contact | null>(null);
  const [searchTerm, setSearchTerm] = useState('');
  const [loading, setLoading] = useState(true);
  const [isAddContactDialogOpen, setIsAddContactDialogOpen] = useState(false);
  const [newContact, setNewContact] = useState({
    first_name: '',
    last_name: '',
    email: '',
    phone: '',
    company: '',
    addressLine1: '',
    addressLine2: '',
    city: '',
    postalCode: '',
    country: '',
    notes: ''
  });
  const { toast } = useToast();

  useEffect(() => {
    loadUsers();
  }, []);

  const loadUsers = async () => {
    try {
      setLoading(true);
      const data = await contactsService.getAll();
      setUsers(data);
    } catch (error) {
      console.error('Error loading users:', error);
      toast({
        title: "Erreur",
        description: "Impossible de charger les utilisateurs",
        variant: "destructive"
      });
    } finally {
      setLoading(false);
    }
  };

  const filteredUsers = users.filter(user => {
    const fullName = `${user.first_name || ''} ${user.last_name || ''}`.toLowerCase();
    const email = (user.email || '').toLowerCase();
    return fullName.includes(searchTerm.toLowerCase()) ||
           email.includes(searchTerm.toLowerCase());
  });

  const getInteractionIcon = (type: string) => {
    switch (type) {
      case 'call': return <Phone className="h-4 w-4" />;
      case 'email': return <Mail className="h-4 w-4" />;
      case 'meeting': return <Calendar className="h-4 w-4" />;
      default: return <MessageSquare className="h-4 w-4" />;
    }
  };

  const handleDeleteUser = async (userId: string) => {
    try {
      await contactsService.delete(userId);
      setUsers(users.filter(user => user.id !== userId));
      if (selectedUser?.id === userId) {
        setSelectedUser(null);
      }
      toast({
        title: "Utilisateur supprimé",
        description: "L'utilisateur a été supprimé avec succès."
      });
    } catch (error) {
      console.error('Error deleting user:', error);
      toast({
        title: "Erreur",
        description: "Impossible de supprimer l'utilisateur",
        variant: "destructive"
      });
    }
  };

  const getInitials = (name: string) => {
    return name.split(' ').map(n => n[0]).join('').toUpperCase();
  };

  const handleAddContact = async () => {
    if (!selectedUser) {
      toast({
        title: "Erreur",
        description: "Veuillez sélectionner un utilisateur",
        variant: "destructive"
      });
      return;
    }

    if (!newContact.first_name || !newContact.last_name || !newContact.email) {
      toast({
        title: "Erreur de validation",
        description: "Veuillez remplir tous les champs obligatoires (Prénom, Nom, Email)",
        variant: "destructive"
      });
      return;
    }

    try {
      await contactsService.create({
        first_name: newContact.first_name,
        last_name: newContact.last_name,
        email: newContact.email,
        phone: newContact.phone || undefined,
        company: newContact.company || undefined,
        address_line1: newContact.addressLine1 || undefined,
        address_line2: newContact.addressLine2 || undefined,
        city: newContact.city || undefined,
        postal_code: newContact.postalCode || undefined,
        country: newContact.country || undefined,
        notes: newContact.notes || undefined,
        is_active: true
      });

      setNewContact({
        first_name: '',
        last_name: '',
        email: '',
        phone: '',
        company: '',
        addressLine1: '',
        addressLine2: '',
        city: '',
        postalCode: '',
        country: '',
        notes: ''
      });
      setIsAddContactDialogOpen(false);
      
      toast({
        title: "Contact créé",
        description: "Le contact a été ajouté avec succès."
      });
    } catch (error: any) {
      console.error('Error creating contact:', error);
      toast({
        title: "Erreur",
        description: error?.response?.data?.message || "Impossible de créer le contact",
        variant: "destructive"
      });
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex justify-between items-center">
        <div>
          <h1 className="text-3xl font-bold text-foreground">Gestion des utilisateurs</h1>
          <p className="text-muted-foreground">Gérez les comptes et permissions utilisateurs</p>
        </div>
        <Button onClick={loadUsers}>
          <Plus className="h-4 w-4 mr-2" />
          Actualiser
        </Button>
      </div>

      <div className="flex gap-6">
        {/* Users List */}
        <div className="w-1/2 space-y-4">
          <div className="relative">
            <Search className="absolute left-3 top-1/2 transform -translate-y-1/2 text-muted-foreground h-4 w-4" />
            <Input
              placeholder="Rechercher un utilisateur..."
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              className="pl-10"
            />
          </div>

          {loading ? (
            <div className="text-center py-8">
              <p className="text-muted-foreground">Chargement...</p>
            </div>
          ) : filteredUsers.length === 0 ? (
            <div className="text-center py-8">
              <p className="text-muted-foreground">Aucun utilisateur trouvé</p>
            </div>
          ) : (
            <div className="space-y-3">
              {filteredUsers.map((user) => (
                <Card
                  key={user.id}
                  className={`cursor-pointer transition-all hover:shadow-md ${
                    selectedUser?.id === user.id ? 'ring-2 ring-primary' : ''
                  }`}
                  onClick={() => setSelectedUser(user)}
                >
                  <CardContent className="p-4">
                    <div className="flex items-center justify-between">
                      <div className="flex items-center gap-3">
                        <Avatar className="h-10 w-10">
                          <AvatarFallback className="bg-primary text-primary-foreground">
                            {getInitials(`${user.first_name || ''} ${user.last_name || ''}`)}
                          </AvatarFallback>
                        </Avatar>
                        <div>
                          <h3 className="font-medium text-foreground">
                            {user.first_name} {user.last_name}
                          </h3>
                          <p className="text-sm text-muted-foreground">{user.email}</p>
                          <div className="flex gap-2 mt-1">
                            <Badge variant={user.is_active ? 'default' : 'destructive'}>
                              {user.is_active ? 'Actif' : 'Inactif'}
                            </Badge>
                          </div>
                        </div>
                      </div>
                      <div className="flex gap-1">
                        <Button 
                          variant="outline" 
                          size="sm"
                          onClick={(e) => {
                            e.stopPropagation();
                            handleDeleteUser(user.id);
                          }}
                        >
                          <Trash2 className="h-4 w-4" />
                        </Button>
                      </div>
                    </div>
                  </CardContent>
                </Card>
              ))}
            </div>
          )}
        </div>

        {/* User Details */}
        <div className="w-1/2">
          {selectedUser ? (
            <div className="space-y-4">
              <Card>
                <CardHeader>
                  <CardTitle className="flex items-center gap-3">
                  <Avatar className="h-12 w-12">
                    <AvatarFallback className="bg-primary text-primary-foreground">
                      {getInitials(`${selectedUser.first_name || ''} ${selectedUser.last_name || ''}`)}
                      </AvatarFallback>
                    </Avatar>
                    <div>
                      <h2 className="text-xl">{selectedUser.first_name} {selectedUser.last_name}</h2>
                      <p className="text-muted-foreground">{selectedUser.email}</p>
                    </div>
                  </CardTitle>
                </CardHeader>
                <CardContent>
                  <div className="grid grid-cols-2 gap-4">
                    <div>
                      <p className="text-sm text-muted-foreground">Statut</p>
                      <Badge variant={selectedUser.is_active ? 'default' : 'destructive'}>
                        {selectedUser.is_active ? 'Actif' : 'Inactif'}
                      </Badge>
                    </div>
                    <div>
                      <p className="text-sm text-muted-foreground">Téléphone</p>
                      <p className="font-medium">{selectedUser.phone || '-'}</p>
                    </div>
                    <div>
                      <p className="text-sm text-muted-foreground">Date de création</p>
                      <p className="font-medium">
                        {new Date(selectedUser.created_at).toLocaleDateString('fr-FR')}
                      </p>
                    </div>
                  </div>
                </CardContent>
              </Card>

              <Card>
                <CardHeader>
                  <CardTitle>Informations supplémentaires</CardTitle>
                </CardHeader>
                <CardContent>
                  <div className="space-y-2">
                    <div>
                      <p className="text-sm text-muted-foreground">Email</p>
                      <p className="font-medium">{selectedUser.email}</p>
                    </div>
                    {selectedUser.phone && (
                      <div>
                        <p className="text-sm text-muted-foreground">Téléphone</p>
                        <p className="font-medium">{selectedUser.phone}</p>
                      </div>
                    )}
                    <div>
                      <p className="text-sm text-muted-foreground">Dernière mise à jour</p>
                      <p className="font-medium">
                        {new Date(selectedUser.updated_at).toLocaleString('fr-FR')}
                      </p>
                    </div>
                  </div>
                </CardContent>
              </Card>

              <Card>
                <CardHeader>
                  <CardTitle>Actions</CardTitle>
                </CardHeader>
                <CardContent>
                  <Dialog open={isAddContactDialogOpen} onOpenChange={setIsAddContactDialogOpen}>
                    <DialogTrigger asChild>
                      <Button className="w-full bg-gradient-primary hover:opacity-90 shadow-soft">
                        <UserPlus className="h-4 w-4 mr-2" />
                        Ajouter un contact
                      </Button>
                    </DialogTrigger>
                    <DialogContent className="max-w-2xl max-h-[90vh] overflow-y-auto">
                      <DialogHeader>
                        <DialogTitle>Ajouter un contact</DialogTitle>
                        <DialogDescription>
                          Créer un nouveau contact pour {selectedUser.first_name} {selectedUser.last_name}
                        </DialogDescription>
                      </DialogHeader>
                      <div className="space-y-4">
                        <div className="grid grid-cols-2 gap-4">
                          <div>
                            <Label htmlFor="first_name">Prénom <span className="text-destructive">*</span></Label>
                            <Input
                              id="first_name"
                              value={newContact.first_name}
                              onChange={(e) => setNewContact({...newContact, first_name: e.target.value})}
                              placeholder="Prénom"
                            />
                          </div>
                          <div>
                            <Label htmlFor="last_name">Nom <span className="text-destructive">*</span></Label>
                            <Input
                              id="last_name"
                              value={newContact.last_name}
                              onChange={(e) => setNewContact({...newContact, last_name: e.target.value})}
                              placeholder="Nom"
                            />
                          </div>
                        </div>
                        <div>
                          <Label htmlFor="email">Email <span className="text-destructive">*</span></Label>
                          <Input
                            id="email"
                            type="email"
                            value={newContact.email}
                            onChange={(e) => setNewContact({...newContact, email: e.target.value})}
                            placeholder="email@example.com"
                          />
                        </div>
                        <div>
                          <Label htmlFor="phone">Téléphone</Label>
                          <Input
                            id="phone"
                            value={newContact.phone}
                            onChange={(e) => setNewContact({...newContact, phone: e.target.value})}
                            placeholder="+213 XXX XXX XXX"
                          />
                        </div>
                        <div>
                          <Label htmlFor="company">Entreprise</Label>
                          <Input
                            id="company"
                            value={newContact.company}
                            onChange={(e) => setNewContact({...newContact, company: e.target.value})}
                            placeholder="Nom de l'entreprise"
                          />
                        </div>
                        <div>
                          <Label htmlFor="addressLine1">Adresse (ligne 1)</Label>
                          <Input
                            id="addressLine1"
                            value={newContact.addressLine1}
                            onChange={(e) => setNewContact({...newContact, addressLine1: e.target.value})}
                            placeholder="Rue, numéro"
                          />
                        </div>
                        <div>
                          <Label htmlFor="addressLine2">Adresse (ligne 2)</Label>
                          <Input
                            id="addressLine2"
                            value={newContact.addressLine2}
                            onChange={(e) => setNewContact({...newContact, addressLine2: e.target.value})}
                            placeholder="Complément d'adresse"
                          />
                        </div>
                        <div className="grid grid-cols-3 gap-4">
                          <div>
                            <Label htmlFor="city">Ville</Label>
                            <Input
                              id="city"
                              value={newContact.city}
                              onChange={(e) => setNewContact({...newContact, city: e.target.value})}
                              placeholder="Ville"
                            />
                          </div>
                          <div>
                            <Label htmlFor="postalCode">Code postal</Label>
                            <Input
                              id="postalCode"
                              value={newContact.postalCode}
                              onChange={(e) => setNewContact({...newContact, postalCode: e.target.value})}
                              placeholder="Code postal"
                            />
                          </div>
                          <div>
                            <Label htmlFor="country">Pays</Label>
                            <Input
                              id="country"
                              value={newContact.country}
                              onChange={(e) => setNewContact({...newContact, country: e.target.value})}
                              placeholder="Pays"
                            />
                          </div>
                        </div>
                        <div>
                          <Label htmlFor="notes">Notes</Label>
                          <Textarea
                            id="notes"
                            value={newContact.notes}
                            onChange={(e) => setNewContact({...newContact, notes: e.target.value})}
                            placeholder="Notes supplémentaires..."
                            rows={3}
                          />
                        </div>
                      </div>
                      <DialogFooter>
                        <Button variant="outline" onClick={() => setIsAddContactDialogOpen(false)}>
                          Annuler
                        </Button>
                        <Button onClick={handleAddContact}>
                          Créer le contact
                        </Button>
                      </DialogFooter>
                    </DialogContent>
                  </Dialog>
                </CardContent>
              </Card>
            </div>
          ) : (
            <Card className="h-64 flex items-center justify-center">
              <div className="text-center">
                <User className="h-12 w-12 text-muted-foreground mx-auto mb-4" />
                <h3 className="text-lg font-medium text-foreground mb-2">Sélectionnez un utilisateur</h3>
                <p className="text-muted-foreground">Cliquez sur un utilisateur pour voir ses détails</p>
              </div>
            </Card>
          )}
        </div>
      </div>
    </div>
  );
}