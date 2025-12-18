import React, { useState, useEffect, useCallback } from 'react';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Button } from '@/components/ui/button';
import { Search, UserPlus } from 'lucide-react';
import { useToast } from '@/hooks/use-toast';
import api from '@/lib/api';

type ContactApi = {
  id: string;
  firstName?: string;
  first_name?: string;
  lastName?: string;
  last_name?: string;
  email?: string;
};

interface Contact {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
}

interface ContactSelectorProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onSelectContact: (contactId: string) => Promise<void>;
}

export const ContactSelector: React.FC<ContactSelectorProps> = ({
  open,
  onOpenChange,
  onSelectContact
}) => {
  const [contacts, setContacts] = useState<Contact[]>([]);
  const [filteredContacts, setFilteredContacts] = useState<Contact[]>([]);
  const [searchTerm, setSearchTerm] = useState('');
  const [isLoading, setIsLoading] = useState(false);
  const { toast } = useToast();

  useEffect(() => {
    if (open) {
      loadContacts();
    }
  }, [open, loadContacts]);

  useEffect(() => {
    const filtered = contacts.filter(contact =>
      `${contact.firstName} ${contact.lastName} ${contact.email}`
        .toLowerCase()
        .includes(searchTerm.toLowerCase())
    );
    setFilteredContacts(filtered);
  }, [searchTerm, contacts]);

  const loadContacts = useCallback(async () => {
    try {
      setIsLoading(true);
      const response = await api.get('/contacts', {
        params: { pageSize: 200, active: true }
      });

      const payload = Array.isArray(response.data)
        ? response.data
        : response.data?.items ?? [];

      const normalized: Contact[] = (payload as ContactApi[]).map((contact) => ({
        id: contact.id,
        firstName: contact.firstName ?? contact.first_name ?? '',
        lastName: contact.lastName ?? contact.last_name ?? '',
        email: contact.email ?? ''
      }));

      setContacts(normalized);
      setFilteredContacts(normalized);
    } catch (error) {
      console.error('Error loading contacts:', error);
      toast({
        title: "Erreur",
        description: "Impossible de charger les contacts",
        variant: "destructive"
      });
    } finally {
      setIsLoading(false);
    }
  }, [toast]);

  const handleSelectContact = async (contactId: string) => {
    try {
      await onSelectContact(contactId);
      onOpenChange(false);
      setSearchTerm('');
    } catch (error) {
      console.error('Error selecting contact:', error);
    }
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-2xl max-h-[80vh]">
        <DialogHeader>
          <DialogTitle>Sélectionner un contact</DialogTitle>
        </DialogHeader>
        
        <div className="space-y-4">
          <div className="relative">
            <Search className="absolute left-3 top-1/2 transform -translate-y-1/2 text-muted-foreground h-4 w-4" />
            <Input
              placeholder="Rechercher un contact..."
              value={searchTerm}
              onChange={(e) => setSearchTerm(e.target.value)}
              className="pl-10"
            />
          </div>

          <div className="max-h-96 overflow-y-auto space-y-2">
            {isLoading ? (
              <div className="text-center py-8 text-muted-foreground">
                Chargement...
              </div>
            ) : filteredContacts.length === 0 ? (
              <div className="text-center py-8 text-muted-foreground">
                Aucun contact trouvé
              </div>
            ) : (
              filteredContacts.map((contact) => (
                <div
                  key={contact.id}
                  className="flex items-center justify-between p-4 border rounded-lg hover:bg-secondary/50 transition-colors"
                >
                  <div>
                    <h3 className="font-semibold">
                      {contact.firstName} {contact.lastName}
                    </h3>
                    <p className="text-sm text-muted-foreground">{contact.email}</p>
                  </div>
                  <Button
                    size="sm"
                    onClick={() => handleSelectContact(contact.id)}
                  >
                    <UserPlus className="h-4 w-4 mr-2" />
                    Ajouter
                  </Button>
                </div>
              ))
            )}
          </div>
        </div>
      </DialogContent>
    </Dialog>
  );
};