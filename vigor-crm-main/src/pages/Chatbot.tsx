import React, { useState, useRef, useEffect } from 'react';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Avatar, AvatarFallback, AvatarImage } from '@/components/ui/avatar';
import { Badge } from '@/components/ui/badge';
import { ScrollArea } from '@/components/ui/scroll-area';
import { Bot, Send, User, Sparkles, RefreshCw, Download, Loader2 } from 'lucide-react';
import { useToast } from '@/hooks/use-toast';
import api from '@/lib/api';

interface ChatMessage {
  id: string;
  content: string;
  sender: 'user' | 'bot';
  timestamp: string;
  type?: 'text' | 'suggestion' | 'action';
  data?: ContactLike[] | OpportunityLike[] | InteractionLike[] | ReminderLike[];
  dataType?: 'contacts' | 'opportunities' | 'interactions' | 'reminders';
}

interface Expert {
  id: string;
  name: string;
  role: string;
  avatar?: string;
}

interface ChatbotResponse {
  response: string;
  action?: 'handover';
  expert?: Expert;
  data?: ContactLike[] | OpportunityLike[] | InteractionLike[] | ReminderLike[];
  dataType?: 'contacts' | 'opportunities' | 'interactions' | 'reminders';
  sessionId?: string;
}

 // Shape of messages returned by the server (supports multiple casings)
 type ServerMessage = {
   id?: string;
   Id?: string;
   text?: string;
   Text?: string;
   senderType?: string;
   SenderType?: string;
   createdAt?: string;
   CreatedAt?: string;
 };

 // Data shapes for structured responses
 type ContactLike = {
   id?: string; Id?: string;
   firstName?: string; FirstName?: string;
   lastName?: string; LastName?: string;
   email?: string; Email?: string;
   company?: string; Company?: string;
 };

 type OpportunityLike = {
   id?: string; Id?: string;
   title?: string; Title?: string;
   stage?: string; Stage?: string;
   amount?: number; Amount?: number;
   currency?: string; Currency?: string;
 };

 type InteractionLike = {
   id?: string; Id?: string;
   subject?: string; Subject?: string;
   content?: string; Content?: string;
   type?: string; Type?: string;
   date?: string; Date?: string;
 };

 type ReminderLike = {
   id?: string; Id?: string;
   title?: string; Title?: string;
   dueDate?: string; DueDate?: string;
 };

const initialMessages: ChatMessage[] = [
  {
    id: '1',
    content: 'Bonjour ! Je suis votre assistant CRM intelligent. Comment puis-je vous aider aujourd\'hui ?',
    sender: 'bot',
    timestamp: new Date().toISOString(),
    type: 'text'
  }
];

const quickSuggestions = [
  'Afficher mes contacts récents',
  'Créer une nouvelle interaction',
  'Générer un rapport de ventes',
  'Rechercher un client',
  'Planifier un rappel',
  'Voir les opportunités ouvertes',
  'Afficher mes interactions récentes'
];

// Helper component to render data
const DataRenderer = ({ data, type }: { data: ContactLike[] | OpportunityLike[] | InteractionLike[] | ReminderLike[], type: 'contacts' | 'opportunities' | 'interactions' | 'reminders' }) => {
  if (!data || !Array.isArray(data)) return null;

  if (data.length === 0) {
    return (
      <div className="mt-2 p-3 bg-muted/30 border border-border/50 rounded-lg text-sm text-muted-foreground italic text-center">
        Pas de données à afficher.
      </div>
    );
  }

  if (type === 'contacts') {
    return (
      <div className="mt-2 space-y-2 w-full max-w-md">
        {(data as ContactLike[]).map((contact) => (
          <div key={contact.id || contact.Id} className="bg-background border rounded p-2 text-sm">
            <div className="font-semibold">
              {contact.firstName || contact.FirstName} {contact.lastName || contact.LastName}
            </div>
            <div className="text-muted-foreground text-xs">{contact.email || contact.Email}</div>
            {(contact.company || contact.Company) && (
              <div className="text-muted-foreground text-xs">{contact.company || contact.Company}</div>
            )}
          </div>
        ))}
      </div>
    );
  }

  if (type === 'opportunities') {
    return (
      <div className="mt-2 space-y-2 w-full max-w-md">
        {(data as OpportunityLike[]).map((deal) => (
          <div key={deal.id || deal.Id} className="bg-background border rounded p-2 text-sm flex justify-between items-center">
            <div>
              <div className="font-semibold">{deal.title || deal.Title}</div>
              <div className="text-muted-foreground text-xs uppercase">{deal.stage || deal.Stage}</div>
            </div>
            <div className="font-bold text-primary">
              {(deal.amount || deal.Amount)?.toLocaleString()} {deal.currency || deal.Currency}
            </div>
          </div>
        ))}
      </div>
    );
  }

  if (type === 'interactions') {
    return (
      <div className="mt-2 space-y-2 w-full max-w-md">
        {(data as InteractionLike[]).map((interaction) => (
          <div key={interaction.id || interaction.Id} className="bg-background border rounded p-2 text-sm">
            <div className="font-semibold">{interaction.subject || interaction.Subject}</div>
            <div className="text-muted-foreground text-xs line-clamp-2">{interaction.content || interaction.Content}</div>
            <div className="flex justify-between items-center mt-1">
              <Badge variant="outline" className="text-[10px] h-5 px-1.5">{interaction.type || interaction.Type}</Badge>
              <span className="text-[10px] text-muted-foreground">
                {new Date(interaction.date || interaction.Date).toLocaleDateString()}
              </span>
            </div>
          </div>
        ))}
      </div>
    );
  }

  return null;
};

export default function Chatbot() {
  const [messages, setMessages] = useState<ChatMessage[]>(initialMessages);
  const [inputValue, setInputValue] = useState('');
  const [isTyping, setIsTyping] = useState(false);
  const [expert, setExpert] = useState<Expert | null>(null);
  const messagesEndRef = useRef<HTMLDivElement>(null);
  const { toast } = useToast();
  const [sessionId, setSessionId] = useState<string | null>(null);
  const [isWaitingForExpert, setIsWaitingForExpert] = useState(false);

  const scrollToBottom = () => {
    messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' });
  };

  useEffect(() => {
    scrollToBottom();
  }, [messages]);

  useEffect(() => {
    const restore = async () => {
      try {
        const res = await api.get('/api/chatbot/active-session');
        if (res.data) {
          const { sessionId: sid, status, expert: expertInfo, messages: serverMessages } = res.data;
          setSessionId(sid);
          if (expertInfo) {
            setExpert({ id: expertInfo.id, name: expertInfo.name, role: expertInfo.role });
            setIsWaitingForExpert(false);
          } else if (status === 'pending') {
            setIsWaitingForExpert(true);
          }
          const formatted = (serverMessages || []).map((m: ServerMessage) => ({
            id: m.id || m.Id,
            content: m.text || m.Text || '',
            sender: (m.senderType || m.SenderType) === 'client' ? 'user' : 'bot',
            timestamp: m.createdAt || m.CreatedAt || new Date().toISOString(),
            type: 'text'
          }));
          setMessages([initialMessages[0], ...formatted]);
          toast({ title: 'Conversation restaurée', description: 'Votre session en cours a été récupérée.' });
        }
      } catch (error) { console.error(error); }
    };
    restore();
  }, []);

  useEffect(() => {
    const interval = setInterval(async () => {
      try {
        const res = await api.get('/api/chatbot/active-session');
        if (res.data) {
          const { sessionId: sid, status, expert: expertInfo, messages: serverMessages } = res.data;
          if (sid && sid !== sessionId) setSessionId(sid);
          if (expertInfo) {
            if (!expert || expert.id !== expertInfo.id) {
              setExpert({ id: expertInfo.id, name: expertInfo.name, role: expertInfo.role });
              setIsWaitingForExpert(false);
            }
          } else if (status === 'pending') {
            setIsWaitingForExpert(true);
          }
          const formatted = (serverMessages || []).map((m: ServerMessage) => ({
            id: m.id || m.Id,
            content: m.text || m.Text || '',
            sender: (m.senderType || m.SenderType) === 'client' ? 'user' : 'bot',
            timestamp: m.createdAt || m.CreatedAt || new Date().toISOString(),
            type: 'text'
          }));
          const newList = [initialMessages[0], ...formatted];
          if (JSON.stringify(newList) !== JSON.stringify(messages)) {
            setMessages(newList);
          }
        }
      } catch (error) { console.error(error); }
    }, 3000);
    return () => clearInterval(interval);
  }, [sessionId, expert, messages]);

  const callChatbotAPI = async (message: string): Promise<ChatbotResponse> => {
    try {
      const response = await api.post<ChatbotResponse>('/api/chatbot/ask', {
        message
      });
      return response.data;
    } catch (error) {
      console.error('Erreur chatbot:', error);
      return { response: 'Je rencontre un problème technique. Veuillez réessayer plus tard.' };
    }
  };

  const handleSendMessage = async () => {
    if (!inputValue.trim()) return;

    const userMessage: ChatMessage = {
      id: Date.now().toString(),
      content: inputValue,
      sender: 'user',
      timestamp: new Date().toISOString(),
      type: 'text'
    };

    setMessages(prev => [...prev, userMessage]);
    setInputValue('');
    setIsTyping(true);

    // Call the real chatbot API
    try {
      const data = await callChatbotAPI(inputValue);

      if (data.sessionId) {
        setSessionId(data.sessionId);
      }

      if (data.action === 'handover') {
        if (data.expert) {
          setExpert(data.expert);
          setIsWaitingForExpert(false);
          toast({ title: 'Mise en relation', description: `Vous êtes maintenant en relation avec ${data.expert.name}.` });
        } else {
          setIsWaitingForExpert(true);
        }
      }

      if (data.response && data.response.trim().length > 0) {
        const botResponse: ChatMessage = {
          id: (Date.now() + 1).toString(),
          content: data.response,
          sender: 'bot',
          timestamp: new Date().toISOString(),
          type: 'text',
          data: data.data,
          dataType: data.dataType
        };
        setMessages(prev => [...prev, botResponse]);
      }
    } catch (error) {
      const errorResponse: ChatMessage = {
        id: (Date.now() + 1).toString(),
        content: 'Désolé, je rencontre un problème technique. Veuillez réessayer.',
        sender: 'bot',
        timestamp: new Date().toISOString(),
        type: 'text'
      };
      setMessages(prev => [...prev, errorResponse]);
    } finally {
      setIsTyping(false);
    }
  };

  const handleSuggestionClick = (suggestion: string) => {
    setInputValue(suggestion);
  };

  const handleClearChat = () => {
    setMessages(initialMessages);
    setExpert(null);
    toast({
      title: "Conversation effacée",
      description: "La conversation a été remise à zéro."
    });
  };

  const handleExportChat = () => {
    const chatData = messages.map(msg => ({
      timestamp: new Date(msg.timestamp).toLocaleString('fr-FR'),
      sender: msg.sender === 'user' ? 'Vous' : (expert ? expert.name : 'Assistant'),
      message: msg.content
    }));

    const dataStr = JSON.stringify(chatData, null, 2);
    const dataUri = 'data:application/json;charset=utf-8,' + encodeURIComponent(dataStr);

    const exportFileDefaultName = `chat-crm-${new Date().toISOString().split('T')[0]}.json`;

    const linkElement = document.createElement('a');
    linkElement.setAttribute('href', dataUri);
    linkElement.setAttribute('download', exportFileDefaultName);
    linkElement.click();

    toast({
      title: "Conversation exportée",
      description: "La conversation a été téléchargée avec succès."
    });
  };

  return (
    <div className="h-[calc(100vh-8rem)] flex gap-6">
      {/* Chat Area */}
      <div className="flex-1 flex flex-col">
        <Card className="flex-1 flex flex-col">
          <CardHeader className="border-b border-border">
            <div className="flex items-center justify-between">
              <div className="flex items-center gap-3">
                <Avatar className="h-10 w-10">
                  <AvatarFallback className={expert ? "bg-blue-600 text-white" : "bg-primary text-primary-foreground"}>
                    {expert ? <User className="h-5 w-5" /> : <Bot className="h-5 w-5" />}
                  </AvatarFallback>
                </Avatar>
                <div>
                  <CardTitle className="text-lg">{expert ? expert.name : 'Assistant CRM'}</CardTitle>
                  <p className="text-sm text-muted-foreground flex items-center gap-1">
                    <div className={`w-2 h-2 ${expert ? 'bg-blue-500' : 'bg-green-500'} rounded-full`}></div>
                    {expert ? expert.role : 'En ligne'}
                  </p>
                </div>
              </div>
              <div className="flex gap-2">
                <Button variant="outline" size="sm" onClick={handleExportChat}>
                  <Download className="h-4 w-4 mr-1" />
                  Exporter
                </Button>
                <Button variant="outline" size="sm" onClick={handleClearChat}>
                  <RefreshCw className="h-4 w-4 mr-1" />
                  Effacer
                </Button>
              </div>
            </div>
          </CardHeader>

          <CardContent className="flex-1 flex flex-col p-0">
            <ScrollArea className="flex-1 p-4">
              <div className="space-y-4">
                {messages.map((message) => (
                  <div
                    key={message.id}
                    className={`flex ${message.sender === 'user' ? 'justify-end' : 'justify-start'}`}
                  >
                    <div className={`flex items-start gap-2 max-w-[80%] ${message.sender === 'user' ? 'flex-row-reverse' : 'flex-row'
                      }`}>
                      <Avatar className="h-8 w-8">
                        <AvatarFallback className={message.sender === 'user' ? 'bg-muted' : (expert && message.sender === 'bot' ? 'bg-blue-600 text-white' : 'bg-primary text-primary-foreground')}>
                          {message.sender === 'user' ? <User className="h-4 w-4" /> : (expert ? <User className="h-4 w-4" /> : <Bot className="h-4 w-4" />)}
                        </AvatarFallback>
                      </Avatar>
                      <div className={`rounded-lg p-3 ${message.sender === 'user'
                        ? 'bg-primary text-primary-foreground'
                        : 'bg-muted'
                        }`}>
                        <p className="text-sm">{message.content}</p>

                        {/* Render structured data if present */}
                        {message.data && message.dataType && (
                          <DataRenderer data={message.data} type={message.dataType} />
                        )}

                        <p className={`text-xs mt-1 ${message.sender === 'user'
                          ? 'text-primary-foreground/70'
                          : 'text-muted-foreground'
                          }`}>
                          {new Date(message.timestamp).toLocaleTimeString('fr-FR', {
                            hour: '2-digit',
                            minute: '2-digit'
                          })}
                        </p>
                      </div>
                    </div>
                  </div>
                ))}

                {isTyping && (
                  <div className="flex justify-start">
                    <div className="flex items-start gap-2">
                      <Avatar className="h-8 w-8">
                        <AvatarFallback className={expert ? "bg-blue-600 text-white" : "bg-primary text-primary-foreground"}>
                          {expert ? <User className="h-4 w-4" /> : <Bot className="h-4 w-4" />}
                        </AvatarFallback>
                      </Avatar>
                      <div className="bg-muted rounded-lg p-3">
                        <div className="flex space-x-1">
                          <div className="w-2 h-2 bg-muted-foreground rounded-full animate-bounce"></div>
                          <div className="w-2 h-2 bg-muted-foreground rounded-full animate-bounce" style={{ animationDelay: '0.1s' }}></div>
                          <div className="w-2 h-2 bg-muted-foreground rounded-full animate-bounce" style={{ animationDelay: '0.2s' }}></div>
                        </div>
                      </div>
                    </div>
                  </div>
                )}

                <div ref={messagesEndRef} />
              </div>
            </ScrollArea>

            <div className="p-4 border-t border-border">
              <div className="flex gap-2">
                <Input
                  placeholder={expert ? `Écrire à ${expert.name}...` : "Tapez votre message..."}
                  value={inputValue}
                  onChange={(e) => setInputValue(e.target.value)}
                  onKeyPress={(e) => {
                    if (e.key === 'Enter') {
                      e.preventDefault();
                      handleSendMessage();
                    }
                  }}
                  className="flex-1"
                />
                <Button onClick={handleSendMessage} disabled={!inputValue.trim()}>
                  <Send className="h-4 w-4" />
                </Button>
              </div>
            </div>
          </CardContent>
        </Card>
      </div>

      {/* Sidebar with suggestions */}
      <div className="w-80">
        <Card>
          <CardHeader>
            <CardTitle className="flex items-center gap-2">
              <Sparkles className="h-5 w-5" />
              Suggestions rapides
            </CardTitle>
          </CardHeader>
          <CardContent className="space-y-2">
            {quickSuggestions.map((suggestion, index) => (
              <Button
                key={index}
                variant="outline"
                className="w-full justify-start text-left h-auto p-3"
                onClick={() => handleSuggestionClick(suggestion)}
              >
                {suggestion}
              </Button>
            ))}
          </CardContent>
        </Card>

        <Card className="mt-4">
          <CardHeader>
            <CardTitle>Statistiques</CardTitle>
          </CardHeader>
          <CardContent className="space-y-3">
            <div className="flex justify-between items-center">
              <span className="text-sm text-muted-foreground">Messages envoyés</span>
              <Badge variant="secondary">{messages.filter(m => m.sender === 'user').length}</Badge>
            </div>
            <div className="flex justify-between items-center">
              <span className="text-sm text-muted-foreground">Réponses reçues</span>
              <Badge variant="secondary">{messages.filter(m => m.sender === 'bot').length}</Badge>
            </div>
            <div className="flex justify-between items-center">
              <span className="text-sm text-muted-foreground">Session active</span>
              <Badge className="bg-green-100 text-green-800">Oui</Badge>
            </div>
            {expert && (
              <div className="flex justify-between items-center pt-2 border-t">
                <span className="text-sm text-muted-foreground">Support</span>
                <Badge className="bg-blue-100 text-blue-800">Expert assigné</Badge>
              </div>
            )}
          </CardContent>
        </Card>
      </div>
    </div>
  );
}