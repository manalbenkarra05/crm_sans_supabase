import React, { useState, useEffect, useCallback } from 'react';
import { Button } from '@/components/ui/button';
import { Textarea } from '@/components/ui/textarea';
import { Badge } from '@/components/ui/badge';
import { Send, Check, CheckCheck, Loader2, X, Eye, Reply } from 'lucide-react';
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover';
import { useToast } from '@/hooks/use-toast';
import { useAuth } from '@/contexts/AuthContext';
import api from '@/lib/api';

interface MeetingMessage {
  id: string;
  senderId: string;
  senderFirstName?: string;
  senderLastName?: string;
  senderEmail?: string;
  subject?: string;
  body: string;
  createdAt: string;
  readCount: number;
  totalRecipients: number;
  isAdmin?: boolean;
  replyToMessageId?: string;
  replyToMessageBody?: string;
}

interface MessageThreadProps {
  interactionId?: string;
  canControlMeeting?: boolean;
  initialEnded?: boolean;
}

export function MessageThread({ interactionId, canControlMeeting, initialEnded = false }: MessageThreadProps) {
  const [messages, setMessages] = useState<MeetingMessage[]>([]);
  const [newMessage, setNewMessage] = useState('');
  const [replyingTo, setReplyingTo] = useState<MeetingMessage | null>(null);
  const [isSending, setIsSending] = useState(false);
  const [ended, setEnded] = useState<boolean>(initialEnded);
  const [viewingMessageId, setViewingMessageId] = useState<string | null>(null);
  const [viewers, setViewers] = useState<any[]>([]);
  const { toast } = useToast();
  const { user } = useAuth();

  const markMessagesAsRead = useCallback(async (messageIds: string[]) => {
    if (!user?.id) return;

    try {
      await Promise.all(
        messageIds.map((messageId) =>
          api.post('/employee/interactions/meetings/messages/seen', { messageId })
        )
      );
    } catch (error) {
      console.error('Error marking messages as read:', error);
    }
  }, [user?.id]);

  const loadMessages = useCallback(async () => {
    try {
      if (!interactionId) return;
      const response = await api.get<MeetingMessage[]>(`/employee/interactions/meetings/interactions/${interactionId}/messages`, {
        params: { pageSize: 200 }
      });
      const data = response.data || [];
      setMessages(data);
      if (data.length > 0) {
        await markMessagesAsRead(data.map(m => m.id));
      }
    } catch (error) {
      console.error('Error loading messages:', error);
    }
  }, [interactionId, markMessagesAsRead]);

  useEffect(() => {
    if (interactionId) {
      loadMessages();
    }
  }, [interactionId, loadMessages]);

  // Auto-scroll vers le bas quand de nouveaux messages arrivent
  const messagesEndRef = React.useRef<HTMLDivElement>(null);
  useEffect(() => {
    messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [messages]);

  const handleSendMessage = async () => {
    if (!newMessage.trim() || !user?.id || !interactionId || ended) {
      if (ended) {
        toast({
          title: "Réunion terminée",
          description: "Vous ne pouvez plus envoyer de messages tant que la réunion n'est pas reprise.",
          variant: "destructive"
        });
      }
      return;
    }

    try {
      setIsSending(true);
      await api.post(`/employee/interactions/meetings/interactions/${interactionId}/messages`, {
        body: newMessage,
        replyToMessageId: replyingTo?.id || undefined
      });
      setNewMessage('');
      setReplyingTo(null);
      toast({
        title: "Message envoyé",
        description: "Votre message a été envoyé avec succès"
      });
      loadMessages();
    } catch (error) {
      console.error('Error sending message:', error);
      toast({
        title: "Erreur",
        description: error?.response?.data?.message || "Impossible d'envoyer le message",
        variant: "destructive"
      });
    } finally {
      setIsSending(false);
    }
  };

  const loadViewers = useCallback(async (messageId: string) => {
    try {
      const response = await api.get(`/employee/interactions/meetings/messages/${messageId}/viewers`);
      setViewers(response.data || []);
    } catch (error) {
      console.error('Error loading viewers:', error);
    }
  }, []);

  const getReadStatus = (message: MeetingMessage) => {
    return { read: message.readCount, total: message.totalRecipients };
  };

  const handleToggleMeeting = async () => {
    if (!interactionId) return;
    try {
      if (!ended) {
        await api.post(`/employee/interactions/meetings/interactions/${interactionId}/end`);
        setEnded(true);
        toast({
          title: 'Réunion terminée',
          description: 'La réunion a été marquée comme terminée.'
        });
      } else {
        await api.post(`/employee/interactions/meetings/interactions/${interactionId}/resume`);
        setEnded(false);
        toast({
          title: 'Réunion reprise',
          description: 'Vous pouvez de nouveau envoyer des messages.'
        });
      }
    } catch (error: any) {
      const message = error?.response?.data?.message || error?.message || (!ended
        ? "Impossible de terminer la réunion"
        : "Impossible de reprendre la réunion");
      toast({
        title: 'Erreur',
        description: message,
        variant: 'destructive'
      });
    }
  };

  return (
    <div className="flex flex-col h-full bg-background" style={{ height: '100%', display: 'flex', flexDirection: 'column' }}>
      {/* Header avec nombre de messages et contrôle de réunion */}
      <div className="border-b p-3 bg-muted/50 flex-shrink-0 flex items-center justify-between gap-2">
        <div className="text-sm font-medium">Messages ({messages.length})</div>
        {canControlMeeting && (
          <Button
            variant="outline"
            size="sm"
            className="text-destructive border-destructive/40"
            onClick={handleToggleMeeting}
          >
            {ended ? 'Reprendre la réunion' : 'Arrêter la réunion'}
          </Button>
        )}
      </div>
      {/* Messages List - Telegram style avec scroll */}
      <div className="flex-1 overflow-y-auto p-4 space-y-1" style={{ flex: '1 1 auto', overflowY: 'auto', minHeight: 0 }}>
        {messages.map((message) => {
          const isOwn = message.senderId === user?.id;
          const isAdminMessage = message.isAdmin === true;
          const readStatus = getReadStatus(message);

          const senderName = message.senderFirstName || message.senderLastName
            ? `${message.senderFirstName || ''} ${message.senderLastName || ''}`.trim()
            : message.senderEmail || 'Utilisateur';

          return (
            <div key={message.id} className={`flex ${isOwn ? 'justify-end' : 'justify-start'} group mb-1`}>
              <div className={`flex gap-2 max-w-[75%] ${isOwn ? 'flex-row-reverse' : 'flex-row'}`}>
                <div className={`rounded-2xl px-4 py-2.5 shadow-sm ${
                  isOwn 
                    ? isAdminMessage
                      ? 'bg-purple-600 text-white rounded-br-sm'
                      : 'bg-primary text-primary-foreground rounded-br-sm'
                    : isAdminMessage
                      ? 'bg-purple-100 text-purple-900 rounded-bl-sm dark:bg-purple-900 dark:text-purple-100'
                      : 'bg-muted rounded-bl-sm'
                }`}>
                  {/* Nom de l'expéditeur pour les messages des autres */}
                  {!isOwn && (
                    <div className="text-xs font-semibold mb-1.5 opacity-90">
                      {senderName}
                    </div>
                  )}

                  {/* Message de réponse */}
                  {message.replyToMessageId && message.replyToMessageBody && (
                    <div className={`mb-2 pl-2 border-l-2 ${
                      isOwn ? 'border-white/30' : 'border-primary/30'
                    } opacity-70`}>
                      <div className="text-xs font-medium mb-1">
                        {isOwn ? 'Vous avez répondu' : 'Réponse à'}
                      </div>
                      <div className="text-xs truncate max-w-[200px]">
                        {message.replyToMessageBody}
                      </div>
                    </div>
                  )}

                  {/* Message body */}
                  <p className="text-sm whitespace-pre-wrap break-words leading-relaxed">{message.body}</p>

                  {/* Footer */}
                  <div className="flex items-center justify-end gap-2 mt-2">
                    <span className="text-[11px] opacity-70">
                      {new Date(message.createdAt).toLocaleTimeString('fr-FR', {
                        hour: '2-digit',
                        minute: '2-digit'
                      })}
                    </span>

                    <div className="flex items-center gap-1">
                      {/* Read receipts for own messages */}
                      {isOwn && readStatus.total > 0 && (
                        <Popover>
                          <PopoverTrigger asChild>
                            <button 
                              className="flex items-center gap-0.5 text-[10px] opacity-60 hover:opacity-100 cursor-pointer"
                              onClick={() => {
                                if (viewingMessageId !== message.id) {
                                  setViewingMessageId(message.id);
                                  loadViewers(message.id);
                                }
                              }}
                            >
                              {readStatus.read > 0 ? (
                                <CheckCheck className="h-3 w-3" />
                              ) : (
                                <Check className="h-3 w-3" />
                              )}
                              <span>{readStatus.read}/{readStatus.total}</span>
                            </button>
                          </PopoverTrigger>
                          <PopoverContent className="w-80">
                            <div className="space-y-2">
                              <div className="font-semibold text-sm">Vues du message</div>
                              {viewingMessageId === message.id && viewers.length > 0 ? (
                                <div className="space-y-1 max-h-60 overflow-y-auto">
                                  {viewers.map((viewer) => (
                                    <div key={viewer.userId} className="text-sm flex justify-between">
                                      <span>{viewer.firstName} {viewer.lastName}</span>
                                      <span className="text-xs text-muted-foreground">
                                        {new Date(viewer.seenAt).toLocaleString('fr-FR')}
                                      </span>
                                    </div>
                                  ))}
                                </div>
                              ) : (
                                <div className="text-sm text-muted-foreground">
                                  {readStatus.read > 0 ? 'Chargement...' : 'Aucune vue pour le moment'}
                                </div>
                              )}
                            </div>
                          </PopoverContent>
                        </Popover>
                      )}

                      {/* Bouton de réponse */}
                      {!isOwn && (
                        <button
                          onClick={() => setReplyingTo(message)}
                          className="opacity-0 group-hover:opacity-100 transition-opacity p-1 hover:bg-background/50 rounded"
                          title="Répondre"
                        >
                          <Reply className="h-3 w-3" />
                        </button>
                      )}
                    </div>
                  </div>
                </div>
              </div>
            </div>
          );
        })}
        <div ref={messagesEndRef} />
      </div>

      {/* Input - Telegram style - Fixe en bas */}
      <div className="flex-shrink-0 p-4 border-t border-border bg-background">
        {replyingTo && (
          <div className="mb-2 p-2 bg-muted rounded-lg flex items-start justify-between gap-2">
            <div className="flex-1">
              <div className="text-xs font-medium mb-1">
                Réponse à {replyingTo.senderFirstName || replyingTo.senderEmail || 'utilisateur'}
              </div>
              <div className="text-xs text-muted-foreground truncate max-w-[400px]">
                {replyingTo.body}
              </div>
            </div>
            <button
              onClick={() => setReplyingTo(null)}
              className="p-1 hover:bg-background rounded"
            >
              <X className="h-4 w-4" />
            </button>
          </div>
        )}
        <div className="flex items-end gap-2">
          <Textarea
            value={newMessage}
            onChange={(e) => setNewMessage(e.target.value)}
            placeholder={replyingTo ? "Votre réponse..." : "Message..."}
            className="resize-none rounded-3xl min-h-[44px] max-h-[200px] py-3 px-4"
            rows={1}
            disabled={ended}
            onKeyDown={(e) => {
              if (e.key === 'Enter' && !e.shiftKey) {
                e.preventDefault();
                handleSendMessage();
              }
            }}
          />
          <Button 
            onClick={handleSendMessage} 
            disabled={!newMessage.trim() || isSending || ended}
            size="icon"
            className="rounded-full h-11 w-11 flex-shrink-0"
          >
            {isSending ? <Loader2 className="h-5 w-5 animate-spin" /> : <Send className="h-5 w-5" />}
          </Button>
        </div>
      </div>
    </div>
  );
}
