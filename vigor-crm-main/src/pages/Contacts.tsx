import React, { useState, useEffect } from 'react';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Badge } from '@/components/ui/badge';
import { Checkbox } from '@/components/ui/checkbox';
import { 
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from '@/components/ui/table';
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog';
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/components/ui/alert-dialog';
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu';
import { Plus, Search, Filter, MoreHorizontal, Download, Upload, Edit, Trash2, X } from 'lucide-react';
import { contactsService, Contact } from '@/services/crmService';
import { useToast } from '@/hooks/use-toast';
import { exportContactsToCSV, parseCSVFile } from '@/services/csvService';
import { useAuth } from '@/contexts/AuthContext';
import api from '@/lib/api';

const Contacts = () => {
  const { user } = useAuth();
  const [searchTerm, setSearchTerm] = useState('');
  const [contacts, setContacts] = useState<Contact[]>([]);
  const [loading, setLoading] = useState(true);
  const [isImporting, setIsImporting] = useState(false);
  const [isDialogOpen, setIsDialogOpen] = useState(false);
  const [isDeleteDialogOpen, setIsDeleteDialogOpen] = useState(false);
  const [selectedContact, setSelectedContact] = useState<Contact | null>(null);
  const [contactToDelete, setContactToDelete] = useState<Contact | null>(null);
  const [filterActive, setFilterActive] = useState<boolean | null>(null);
  const [showFilters, setShowFilters] = useState(false);
  const fileInputRef = React.useRef<HTMLInputElement>(null);
  const { toast } = useToast();

  // Form state
  const [formData, setFormData] = useState({
    first_name: '',
    last_name: '',
    email: '',
    phone: '',
    is_active: true,
  });

  useEffect(() => {
    loadContacts();
  }, []);

  const loadContacts = async () => {
    try {
      setLoading(true);
      const data = await contactsService.getAll();
      setContacts(data);
    } catch (error) {
      console.error('Error loading contacts:', error);
      toast({
        title: "Erreur",
        description: "Impossible de charger les contacts",
        variant: "destructive"
      });
    } finally {
      setLoading(false);
    }
  };

  const filteredContacts = Array.isArray(contacts) ? contacts.filter(contact => {
    const fullName = `${contact.first_name || ''} ${contact.last_name || ''}`.toLowerCase();
    const email = (contact.email || '').toLowerCase();
    const matchesSearch = fullName.includes(searchTerm.toLowerCase()) ||
           email.includes(searchTerm.toLowerCase());
    
    // Filter by active status
    if (filterActive !== null) {
      return matchesSearch && contact.is_active === filterActive;
    }
    
    return matchesSearch;
  }) : [];

  const getStatusBadge = (isActive: boolean) => {
    return isActive 
      ? 'bg-success/10 text-success border-success/20'
      : 'bg-muted text-muted-foreground border-border';
  };

  const handleExportCSV = async () => {
    try {
      // Utiliser l'API backend pour exporter avec tous les champs (y compris adresses)
      const response = await api.get('/contacts/export', {
        params: {
          text: searchTerm || undefined,
          active: filterActive !== null ? filterActive : undefined
        },
        responseType: 'blob'
      });

      // Créer un lien de téléchargement
      const url = window.URL.createObjectURL(new Blob([response.data]));
      const link = document.createElement('a');
      link.href = url;
      link.setAttribute('download', `contacts_${new Date().toISOString().split('T')[0]}.csv`);
      document.body.appendChild(link);
      link.click();
      link.remove();
      window.URL.revokeObjectURL(url);

      toast({
        title: "Export réussi",
        description: "Les contacts ont été exportés avec succès."
      });
    } catch (error: any) {
      console.error('Error exporting contacts:', error);
      toast({
        title: "Erreur",
        description: error?.response?.data?.message || "Impossible d'exporter les contacts",
        variant: "destructive"
      });
    }
  };

  const handleImportCSV = async (event: React.ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0];
    if (!file) return;

    try {
      setIsImporting(true);
      const parsedContacts = await parseCSVFile(file);
      
      let successCount = 0;
      let errorCount = 0;

      for (const contact of parsedContacts) {
        try {
          // Validate required fields
          if (!contact.first_name || !contact.last_name || !contact.email) {
            errorCount++;
            continue;
          }
          
          await contactsService.create({
            first_name: contact.first_name,
            last_name: contact.last_name,
            email: contact.email,
            phone: contact.phone || null,
            is_active: contact.is_active !== undefined ? contact.is_active : true
          });
          successCount++;
        } catch (error) {
          errorCount++;
        }
      }

      await loadContacts();
      
      toast({
        title: "Import terminé",
        description: `${successCount} contacts importés${errorCount > 0 ? `, ${errorCount} erreurs` : ''}.`
      });
    } catch (error) {
      toast({
        title: "Erreur d'import",
        description: "Le fichier CSV n'a pas pu être importé.",
        variant: "destructive"
      });
    } finally {
      setIsImporting(false);
      if (fileInputRef.current) {
        fileInputRef.current.value = '';
      }
    }
  };

  const openCreateDialog = () => {
    setSelectedContact(null);
    setFormData({
      first_name: '',
      last_name: '',
      email: '',
      phone: '',
      is_active: true,
    });
    setIsDialogOpen(true);
  };

  const openEditDialog = (contact: Contact) => {
    setSelectedContact(contact);
    setFormData({
      first_name: contact.first_name || '',
      last_name: contact.last_name || '',
      email: contact.email || '',
      phone: contact.phone || '',
      is_active: contact.is_active,
    });
    setIsDialogOpen(true);
  };

  const handleSaveContact = async () => {
    try {
      // Validation
      if (!formData.first_name || !formData.last_name || !formData.email) {
        toast({
          title: "Erreur de validation",
          description: "Veuillez remplir tous les champs obligatoires",
          variant: "destructive"
        });
        return;
      }

      if (selectedContact) {
        // Update
        await contactsService.update(selectedContact.id, formData);
        toast({
          title: "Succès",
          description: "Contact mis à jour avec succès"
        });
      } else {
        // Create
        await contactsService.create(formData);
        toast({
          title: "Succès",
          description: "Contact créé avec succès"
        });
      }

      setIsDialogOpen(false);
      await loadContacts();
    } catch (error: any) {
      console.error('Error saving contact:', error);
      toast({
        title: "Erreur",
        description: error?.response?.data?.message || "Impossible de sauvegarder le contact",
        variant: "destructive"
      });
    }
  };

  const handleDeleteClick = (contact: Contact) => {
    setContactToDelete(contact);
    setIsDeleteDialogOpen(true);
  };

  const handleDeleteConfirm = async () => {
    if (!contactToDelete) return;

    try {
      await contactsService.delete(contactToDelete.id);
      toast({
        title: "Succès",
        description: "Contact supprimé avec succès"
      });
      setIsDeleteDialogOpen(false);
      setContactToDelete(null);
      await loadContacts();
    } catch (error: any) {
      console.error('Error deleting contact:', error);
      toast({
        title: "Erreur",
        description: error?.response?.data?.message || "Impossible de supprimer le contact",
        variant: "destructive"
      });
    }
  };

  const isAdmin = user?.role === 'admin';

  return (
    <div className="space-y-6">
      {/* Header */}
      <div className="flex justify-between items-center">
        <div>
          <h1 className="text-3xl font-bold">Contacts</h1>
          <p className="text-muted-foreground">
            Gérez votre base de contacts clients
          </p>
        </div>
        <div className="flex gap-2">
          <input
            ref={fileInputRef}
            type="file"
            accept=".csv"
            onChange={handleImportCSV}
            className="hidden"
          />
          <Button 
            variant="outline"
            onClick={handleExportCSV}
            className="border-border hover:bg-accent"
          >
            <Download className="w-4 h-4 mr-2" />
            Exporter CSV
          </Button>
          {isAdmin && (
            <Button 
              variant="outline"
              onClick={() => fileInputRef.current?.click()}
              disabled={isImporting}
              className="border-border hover:bg-accent"
            >
              <Upload className="w-4 h-4 mr-2" />
              {isImporting ? 'Import...' : 'Importer CSV'}
            </Button>
          )}
          <Button className="bg-gradient-primary hover:opacity-90 shadow-soft" onClick={openCreateDialog}>
            <Plus className="w-4 h-4 mr-2" />
            Nouveau contact
          </Button>
        </div>
      </div>

      {/* Search and Filters */}
      <Card className="shadow-soft border-0 bg-gradient-card">
        <CardContent className="p-4">
          <div className="flex gap-4">
            <div className="relative flex-1">
              <Search className="absolute left-3 top-1/2 transform -translate-y-1/2 text-muted-foreground w-4 h-4" />
              <Input
                placeholder="Rechercher par nom, email..."
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
                className="pl-10"
              />
            </div>
            <Button 
              variant="outline" 
              className="flex items-center gap-2"
              onClick={() => setShowFilters(!showFilters)}
            >
              <Filter className="w-4 h-4" />
              Filtres
              {filterActive !== null && (
                <Badge variant="secondary" className="ml-1">
                  1
                </Badge>
              )}
            </Button>
          </div>
          
          {showFilters && (
            <div className="mt-4 pt-4 border-t flex gap-4 items-center">
              <Label className="text-sm">Statut:</Label>
              <div className="flex gap-4">
                <div className="flex items-center gap-2">
                  <Checkbox
                    id="filter-all"
                    checked={filterActive === null}
                    onCheckedChange={() => setFilterActive(null)}
                  />
                  <Label htmlFor="filter-all" className="font-normal cursor-pointer">
                    Tous
                  </Label>
                </div>
                <div className="flex items-center gap-2">
                  <Checkbox
                    id="filter-active"
                    checked={filterActive === true}
                    onCheckedChange={() => setFilterActive(true)}
                  />
                  <Label htmlFor="filter-active" className="font-normal cursor-pointer">
                    Actifs
                  </Label>
                </div>
                <div className="flex items-center gap-2">
                  <Checkbox
                    id="filter-inactive"
                    checked={filterActive === false}
                    onCheckedChange={() => setFilterActive(false)}
                  />
                  <Label htmlFor="filter-inactive" className="font-normal cursor-pointer">
                    Inactifs
                  </Label>
                </div>
              </div>
              {filterActive !== null && (
                <Button
                  variant="ghost"
                  size="sm"
                  onClick={() => setFilterActive(null)}
                  className="ml-auto"
                >
                  <X className="w-4 h-4 mr-1" />
                  Réinitialiser
                </Button>
              )}
            </div>
          )}
        </CardContent>
      </Card>

      {/* Contacts Table */}
      <Card className="shadow-soft border-0 bg-gradient-card">
        <CardHeader>
          <CardTitle>Liste des contacts ({filteredContacts.length})</CardTitle>
          <CardDescription>
            Tous vos contacts et leurs informations principales
          </CardDescription>
        </CardHeader>
        <CardContent>
          {loading ? (
            <div className="text-center py-8">
              <p className="text-muted-foreground">Chargement...</p>
            </div>
          ) : filteredContacts.length === 0 ? (
            <div className="text-center py-8">
              <p className="text-muted-foreground">Aucun contact trouvé</p>
            </div>
          ) : (
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Nom</TableHead>
                  <TableHead>Email</TableHead>
                  <TableHead>Téléphone</TableHead>
                  <TableHead>Statut</TableHead>
                  <TableHead>Date création</TableHead>
                  {isAdmin && <TableHead className="w-[50px]">Actions</TableHead>}
                </TableRow>
              </TableHeader>
              <TableBody>
                {filteredContacts.map((contact) => (
                  <TableRow key={contact.id} className="hover:bg-secondary/50">
                    <TableCell className="font-medium">
                      {contact.first_name} {contact.last_name}
                    </TableCell>
                    <TableCell className="text-muted-foreground">{contact.email}</TableCell>
                    <TableCell className="text-muted-foreground">{contact.phone || '-'}</TableCell>
                    <TableCell>
                      <Badge variant="outline" className={getStatusBadge(contact.is_active)}>
                        {contact.is_active ? 'Actif' : 'Inactif'}
                      </Badge>
                    </TableCell>
                    <TableCell className="text-muted-foreground">
                      {new Date(contact.created_at).toLocaleDateString('fr-FR')}
                    </TableCell>
                    {isAdmin && (
                      <TableCell>
                        <DropdownMenu>
                          <DropdownMenuTrigger asChild>
                            <Button variant="ghost" size="sm">
                              <MoreHorizontal className="w-4 h-4" />
                            </Button>
                          </DropdownMenuTrigger>
                          <DropdownMenuContent align="end">
                            <DropdownMenuLabel>Actions</DropdownMenuLabel>
                            <DropdownMenuSeparator />
                            <DropdownMenuItem onClick={() => openEditDialog(contact)}>
                              <Edit className="w-4 h-4 mr-2" />
                              Modifier
                            </DropdownMenuItem>
                            <DropdownMenuItem 
                              onClick={() => handleDeleteClick(contact)}
                              className="text-destructive"
                            >
                              <Trash2 className="w-4 h-4 mr-2" />
                              Supprimer
                            </DropdownMenuItem>
                          </DropdownMenuContent>
                        </DropdownMenu>
                      </TableCell>
                    )}
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          )}
        </CardContent>
      </Card>

      {/* Quick Stats */}
      <div className="grid gap-4 md:grid-cols-3">
        <Card className="shadow-soft border-0 bg-gradient-card">
          <CardContent className="p-4">
            <div className="flex items-center justify-between">
              <div>
                <p className="text-sm text-muted-foreground">Contacts actifs</p>
                <p className="text-2xl font-bold text-success">
                  {Array.isArray(contacts) ? contacts.filter(c => c.is_active).length : 0}
                </p>
              </div>
              <div className="w-12 h-12 bg-success/10 rounded-lg flex items-center justify-center">
                <div className="w-6 h-6 bg-success rounded-full"></div>
              </div>
            </div>
          </CardContent>
        </Card>

        <Card className="shadow-soft border-0 bg-gradient-card">
          <CardContent className="p-4">
            <div className="flex items-center justify-between">
              <div>
                <p className="text-sm text-muted-foreground">Contacts inactifs</p>
                <p className="text-2xl font-bold text-info">
                  {Array.isArray(contacts) ? contacts.filter(c => !c.is_active).length : 0}
                </p>
              </div>
              <div className="w-12 h-12 bg-info/10 rounded-lg flex items-center justify-center">
                <div className="w-6 h-6 bg-info rounded-full"></div>
              </div>
            </div>
          </CardContent>
        </Card>

        <Card className="shadow-soft border-0 bg-gradient-card">
          <CardContent className="p-4">
            <div className="flex items-center justify-between">
              <div>
                <p className="text-sm text-muted-foreground">Total contacts</p>
                <p className="text-2xl font-bold text-primary">
                  {Array.isArray(contacts) ? contacts.length : 0}
                </p>
              </div>
              <div className="w-12 h-12 bg-primary/10 rounded-lg flex items-center justify-center">
                <div className="w-6 h-6 bg-primary rounded-full"></div>
              </div>
            </div>
          </CardContent>
        </Card>
      </div>

      {/* Create/Edit Dialog */}
      <Dialog open={isDialogOpen} onOpenChange={setIsDialogOpen}>
        <DialogContent className="sm:max-w-[500px]">
          <DialogHeader>
            <DialogTitle>
              {selectedContact ? 'Modifier le contact' : 'Nouveau contact'}
            </DialogTitle>
            <DialogDescription>
              {selectedContact 
                ? 'Modifiez les informations du contact' 
                : 'Remplissez les informations pour créer un nouveau contact'}
            </DialogDescription>
          </DialogHeader>
          <div className="grid gap-4 py-4">
            <div className="grid grid-cols-2 gap-4">
              <div className="grid gap-2">
                <Label htmlFor="first_name">Prénom *</Label>
                <Input
                  id="first_name"
                  value={formData.first_name}
                  onChange={(e) => setFormData({ ...formData, first_name: e.target.value })}
                  placeholder="Prénom"
                />
              </div>
              <div className="grid gap-2">
                <Label htmlFor="last_name">Nom *</Label>
                <Input
                  id="last_name"
                  value={formData.last_name}
                  onChange={(e) => setFormData({ ...formData, last_name: e.target.value })}
                  placeholder="Nom"
                />
              </div>
            </div>
            <div className="grid gap-2">
              <Label htmlFor="email">Email *</Label>
              <Input
                id="email"
                type="email"
                value={formData.email}
                onChange={(e) => setFormData({ ...formData, email: e.target.value })}
                placeholder="email@example.com"
              />
            </div>
            <div className="grid gap-2">
              <Label htmlFor="phone">Téléphone</Label>
              <Input
                id="phone"
                type="tel"
                value={formData.phone}
                onChange={(e) => setFormData({ ...formData, phone: e.target.value })}
                placeholder="+33 6 12 34 56 78"
              />
            </div>
            <div className="flex items-center gap-2">
              <Checkbox
                id="is_active"
                checked={formData.is_active}
                onCheckedChange={(checked) => setFormData({ ...formData, is_active: checked === true })}
              />
              <Label htmlFor="is_active" className="font-normal cursor-pointer">
                Contact actif
              </Label>
            </div>
          </div>
          <DialogFooter>
            <Button variant="outline" onClick={() => setIsDialogOpen(false)}>
              Annuler
            </Button>
            <Button onClick={handleSaveContact} className="bg-gradient-primary">
              {selectedContact ? 'Enregistrer' : 'Créer'}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>

      {/* Delete Confirmation Dialog */}
      <AlertDialog open={isDeleteDialogOpen} onOpenChange={setIsDeleteDialogOpen}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Êtes-vous sûr ?</AlertDialogTitle>
            <AlertDialogDescription>
              Cette action ne peut pas être annulée. Cela supprimera définitivement le contact{' '}
              <strong>{contactToDelete?.first_name} {contactToDelete?.last_name}</strong>.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>Annuler</AlertDialogCancel>
            <AlertDialogAction
              onClick={handleDeleteConfirm}
              className="bg-destructive text-destructive-foreground hover:bg-destructive/90"
            >
              Supprimer
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  );
};

export default Contacts;
