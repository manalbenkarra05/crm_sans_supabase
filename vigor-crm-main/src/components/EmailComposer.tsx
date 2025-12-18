import React, { useState } from 'react';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Label } from '@/components/ui/label';
import { Textarea } from '@/components/ui/textarea';
import { Send, Paperclip, X } from 'lucide-react';
import { useToast } from '@/hooks/use-toast';
import api from '@/lib/api';

interface EmailComposerProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  to?: string;
  toUserId?: string;
  subject?: string;
  replyTo?: string;
  mode?: 'new' | 'reply';
}

export function EmailComposer({ 
  open, 
  onOpenChange, 
  to = '', 
  toUserId,
  subject = '', 
  replyTo,
  mode = 'new'
}: EmailComposerProps) {
  const [emailData, setEmailData] = useState({
    to,
    subject: mode === 'reply' && subject ? `Re: ${subject}` : subject,
    content: ''
  });
  const [isSending, setIsSending] = useState(false);
  const { toast } = useToast();

  const handleSend = async () => {
    if (!emailData.to || !emailData.subject || !emailData.content) {
      toast({
        title: "Champs manquants",
        description: "Veuillez remplir tous les champs",
        variant: "destructive"
      });
      return;
    }

    if (!toUserId) {
      toast({
        title: "Destinataire inconnu",
        description: "Cette action nécessite un utilisateur cible du CRM.",
        variant: "destructive"
      });
      return;
    }

    try {
      setIsSending(true);

      await api.post('/employee/interactions/emails', {
        toUserId,
        subject: emailData.subject,
        body: emailData.content
      });

      toast({
        title: "Email envoyé",
        description: "Votre email a été envoyé avec succès"
      });

      // Reset form and close
      setEmailData({ to: '', subject: '', content: '' });
      onOpenChange(false);
    } catch (error) {
      console.error('Error sending email:', error);
      toast({
        title: "Erreur",
        description: "Impossible d'envoyer l'email",
        variant: "destructive"
      });
    } finally {
      setIsSending(false);
    }
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-3xl max-h-[90vh] flex flex-col">
        <DialogHeader>
          <DialogTitle>
            {mode === 'reply' ? 'Répondre à l\'email' : 'Nouveau message'}
          </DialogTitle>
        </DialogHeader>

        <div className="flex-1 overflow-y-auto space-y-4">
          <div className="space-y-2">
            <Label htmlFor="to">Destinataire</Label>
            <Input
              id="to"
              type="email"
              value={emailData.to}
              onChange={(e) => setEmailData({ ...emailData, to: e.target.value })}
              placeholder="email@example.com"
              disabled={mode === 'reply'}
            />
          </div>

          <div className="space-y-2">
            <Label htmlFor="subject">Objet</Label>
            <Input
              id="subject"
              value={emailData.subject}
              onChange={(e) => setEmailData({ ...emailData, subject: e.target.value })}
              placeholder="Objet de l'email"
            />
          </div>

          <div className="space-y-2">
            <Label htmlFor="content">Message</Label>
            <Textarea
              id="content"
              value={emailData.content}
              onChange={(e) => setEmailData({ ...emailData, content: e.target.value })}
              placeholder="Composez votre message..."
              className="min-h-[300px] font-sans"
            />
          </div>

          {replyTo && (
            <div className="text-xs text-muted-foreground p-3 bg-muted rounded-lg">
              <p className="font-semibold mb-1">En réponse à:</p>
              <p>{replyTo}</p>
            </div>
          )}
        </div>

        <div className="flex items-center justify-between pt-4 border-t">
          <Button
            variant="outline"
            size="sm"
            disabled={isSending}
          >
            <Paperclip className="h-4 w-4 mr-2" />
            Joindre un fichier
          </Button>

          <div className="flex gap-2">
            <Button
              variant="outline"
              onClick={() => onOpenChange(false)}
              disabled={isSending}
            >
              Annuler
            </Button>
            <Button
              onClick={handleSend}
              disabled={isSending}
            >
              {isSending ? (
                <>Envoi...</>
              ) : (
                <>
                  <Send className="h-4 w-4 mr-2" />
                  Envoyer
                </>
              )}
            </Button>
          </div>
        </div>
      </DialogContent>
    </Dialog>
  );
}