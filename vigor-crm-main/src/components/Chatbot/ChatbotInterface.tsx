import React, { useState, useRef, useEffect } from 'react';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Avatar, AvatarFallback } from '@/components/ui/avatar';
import { Badge } from '@/components/ui/badge';
import { ScrollArea } from '@/components/ui/scroll-area';
import { Bot, Send, User, Sparkles, RefreshCw, Download } from 'lucide-react';
import { useToast } from '@/hooks/use-toast';
import api from '@/lib/api';

interface ChatMessage {
    id: string;
    content: string;
    sender: 'user' | 'bot';
    timestamp: string;
    type?: 'text' | 'suggestion' | 'action';
    data?: any;
    dataType?: 'contacts' | 'opportunities' | 'reminders';
}

interface Expert {
    id: string;
    name: string;
    role: string;
    avatar?: string;
}

interface ChatbotResponse {
    response: string;
    action?: 'handover' | 'waiting_for_expert';
    sessionId?: string;
    expert?: Expert;
    data?: any;
    dataType?: 'contacts' | 'opportunities' | 'reminders';
}

interface ChatbotInterfaceProps {
    mode: 'public' | 'internal';
    initialMessage?: string;
    suggestions?: string[];
    className?: string;
    layout?: 'sidebar' | 'compact';
}

// Helper component to render data
const DataRenderer = ({ data, type }: { data: any, type: string }) => {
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
                {data.map((contact: any) => (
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
                {data.map((deal: any) => (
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
                {data.map((interaction: any) => (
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

export function ChatbotInterface({ mode, initialMessage, suggestions, className, layout = 'sidebar' }: ChatbotInterfaceProps) {
    const defaultInitialMessage = React.useMemo<ChatMessage>(() => ({
        id: '1',
        content: initialMessage || 'Bonjour ! Je suis votre assistant CRM intelligent. Comment puis-je vous aider aujourd\'hui ?',
        sender: 'bot',
        timestamp: new Date().toISOString(),
        type: 'text'
    }), [initialMessage]);

    const [messages, setMessages] = useState<ChatMessage[]>(() => {
        const saved = localStorage.getItem('chatbot_messages');
        return saved ? JSON.parse(saved) : [defaultInitialMessage];
    });
    const [inputValue, setInputValue] = useState('');
    const [isTyping, setIsTyping] = useState(false);
    const [expert, setExpert] = useState<Expert | null>(null);
    const messagesEndRef = useRef<HTMLDivElement>(null);
    const { toast } = useToast();

    const [sessionId, setSessionId] = useState<string | null>(() => {
        return localStorage.getItem('chatbot_session_id');
    });
    const [isWaitingForExpert, setIsWaitingForExpert] = useState(false);

    const scrollToBottom = () => {
        messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' });
    };

    useEffect(() => {
        scrollToBottom();
        localStorage.setItem('chatbot_messages', JSON.stringify(messages));
    }, [messages]);

    useEffect(() => {
        if (sessionId) {
            localStorage.setItem('chatbot_session_id', sessionId);
        } else {
            localStorage.removeItem('chatbot_session_id');
        }
    }, [sessionId]);

    // Restore active session from server on mount (handle page reload/relogin)
    useEffect(() => {
        const checkActiveSession = async () => {
            try {
                const res = await api.get('/api/chatbot/active-session');
                if (res.data) {
                    const { sessionId, status, expert, messages } = res.data;
                    setSessionId(sessionId);

                    if (expert) {
                        setExpert(expert);
                        setIsWaitingForExpert(false);
                    } else if (status === 'pending') {
                        setIsWaitingForExpert(true);
                    }

                    const formattedMessages = messages.map((m: any) => ({
                        id: m.id || m.Id,
                        content: m.text || m.Text,
                        sender: (m.senderType || m.SenderType) === 'client' ? 'user' : 'bot',
                        timestamp: m.createdAt || m.CreatedAt,
                        type: 'text'
                    }));

                    setMessages([defaultInitialMessage, ...formattedMessages]);

                    toast({
                        title: "Conversation restaurée",
                        description: "Votre session d'aide en cours a été récupérée."
                    });
                }
            } catch (error) {
                // Silent fail if no session or not auth
            }
        };

        checkActiveSession();
    }, []);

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



    // Poll for session updates (messages and status)
    useEffect(() => {
        const pollSession = async () => {
            try {
                // Always check for the active session source of truth
                const res = await api.get('/api/chatbot/active-session');

                if (res.data) {
                    const { sessionId: serverSessionId, status, expert: expertData, messages: serverMessages } = res.data;

                    // Sync session ID if different (e.g. case sensitivity or initial load mismatch)
                    if (serverSessionId !== sessionId) {
                        setSessionId(serverSessionId);
                    }

                    // Update expert if changed
                    if (expertData) {
                        if (!expert || expert.id !== expertData.id) {
                            setExpert(expertData);
                            setIsWaitingForExpert(false);
                            toast({ title: "Un expert a rejoint la conversation" });
                        }
                    } else if (status === 'pending') {
                        // If pending and no expert yet
                        setIsWaitingForExpert(true);
                    }

                    // Update messages
                    const formattedMessages = serverMessages.map((m: any) => ({
                        id: m.id || m.Id,
                        content: m.text || m.Text || m.message || m.Message || '',
                        sender: (m.senderType || m.SenderType) === 'client' ? 'user' : 'bot',
                        timestamp: m.createdAt || m.CreatedAt || new Date().toISOString(),
                        type: 'text'
                    }));

                    // Compare content to avoid unnecessary re-renders
                    // We compare the JSON string of the messages array (excluding the default welcome message if present in state but not server)
                    // Actually, simpler to just reconstruct the full list and compare
                    const newMessagesList = [defaultInitialMessage, ...formattedMessages];

                    if (JSON.stringify(newMessagesList) !== JSON.stringify(messages)) {
                        setMessages(newMessagesList);
                    }
                } else {
                    // No active session on server
                    if (sessionId) {
                        // If we had a session locally but it's gone from server (closed), clear it
                        handleClearChat();

                        // For now, let's just reset the expert status
                        if (expert) setExpert(null);
                        if (isWaitingForExpert) setIsWaitingForExpert(false);
                    }
                }
            } catch (error) {
                console.error("Polling error", error);
            }
        };

        // Poll immediately on mount/change, then interval
        // But we want to avoid double calling if useEffect runs twice.
        // The interval is enough.
        const interval = setInterval(pollSession, 3000);
        return () => clearInterval(interval);
    }, [sessionId, expert, messages, defaultInitialMessage]);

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

        try {
            const data = await callChatbotAPI(inputValue);

            if (data.sessionId) {
                setSessionId(data.sessionId);
            }

            if (data.action === 'handover') {
                if (data.expert) {
                    setExpert(data.expert);
                    setIsWaitingForExpert(false);
                    toast({
                        title: "Mise en relation",
                        description: `Vous êtes maintenant en relation avec ${data.expert.name}.`,
                    });
                }
            } else if (data.action === 'waiting_for_expert') {
                setIsWaitingForExpert(true);
            }

            if (data.response) {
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
            // ... error handling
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

    const handleClearChat = async () => {
        if (sessionId) {
            try {
                await api.post(`/api/chatbot/session/${sessionId}/close`);
            } catch (e) {
                console.error("Failed to close session on server", e);
            }
        }
        setMessages([defaultInitialMessage]);
        setExpert(null);
        setSessionId(null);
        setIsWaitingForExpert(false);
        localStorage.removeItem('chatbot_session_id');
        localStorage.removeItem('chatbot_messages');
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
        <div className={`flex gap-6 ${className || 'h-full'}`}>
            {/* Chat Area */}
            <div className="flex-1 flex flex-col h-full">
                <Card className="flex-1 flex flex-col h-full border-0 shadow-none sm:border sm:shadow-sm">
                    <CardHeader className="border-b border-border py-4 bg-muted/30">
                        <div className="flex items-center justify-between">
                            <div className="flex items-center gap-3">
                                <Avatar className="h-10 w-10 sm:h-12 sm:w-12 border-2 border-background shadow-sm">
                                    <AvatarFallback className={expert ? "bg-blue-600 text-white" : "bg-primary text-primary-foreground"}>
                                        {expert ? <User className="h-6 w-6" /> : <Bot className="h-6 w-6" />}
                                    </AvatarFallback>
                                </Avatar>
                                <div>
                                    <CardTitle className="text-lg sm:text-xl font-bold">{expert ? expert.name : (mode === 'public' ? 'Assistant Public' : 'Assistant CRM')}</CardTitle>
                                    <div className="flex items-center gap-1.5 mt-0.5">
                                        <span className={`relative flex h-2.5 w-2.5`}>
                                            <span className={`animate-ping absolute inline-flex h-full w-full rounded-full opacity-75 ${expert ? 'bg-blue-500' : 'bg-green-500'}`}></span>
                                            <span className={`relative inline-flex rounded-full h-2.5 w-2.5 ${expert ? 'bg-blue-500' : 'bg-green-500'}`}></span>
                                        </span>
                                        <span className="text-xs sm:text-sm text-muted-foreground font-medium">{expert ? expert.role : 'En ligne'}</span>
                                    </div>
                                </div>
                            </div>
                            <div className="flex gap-1">
                                <Button variant="ghost" size="icon" className="h-9 w-9 hover:bg-background/80" onClick={handleExportChat} title="Exporter">
                                    <Download className="h-4 w-4" />
                                </Button>
                                <Button variant="ghost" size="icon" className="h-9 w-9 hover:bg-background/80" onClick={handleClearChat} title="Effacer">
                                    <RefreshCw className="h-4 w-4" />
                                </Button>
                            </div>
                        </div>
                    </CardHeader>

                    <CardContent className="flex-1 flex flex-col p-0 overflow-hidden bg-muted/5">
                        <ScrollArea className="flex-1 p-4 sm:p-6">
                            <div className="space-y-6">
                                {messages.map((message) => (
                                    <div
                                        key={message.id}
                                        className={`flex ${message.sender === 'user' ? 'justify-end' : 'justify-start'}`}
                                    >
                                        <div className={`flex items-start gap-3 max-w-[90%] ${message.sender === 'user' ? 'flex-row-reverse' : 'flex-row'
                                            }`}>
                                            <Avatar className="h-8 w-8 hidden sm:block mt-1">
                                                <AvatarFallback className={message.sender === 'user' ? 'bg-muted' : (expert && message.sender === 'bot' ? 'bg-blue-600 text-white' : 'bg-primary text-primary-foreground')}>
                                                    {message.sender === 'user' ? <User className="h-4 w-4" /> : (expert ? <User className="h-4 w-4" /> : <Bot className="h-4 w-4" />)}
                                                </AvatarFallback>
                                            </Avatar>
                                            <div className={`rounded-2xl px-4 py-3 shadow-sm ${message.sender === 'user'
                                                ? 'bg-primary text-primary-foreground rounded-tr-none'
                                                : 'bg-card border border-border/50 rounded-tl-none'
                                                }`}>
                                                <p className="text-sm sm:text-base leading-relaxed whitespace-pre-wrap">{message.content}</p>

                                                {/* Render structured data if present */}
                                                {message.data && message.dataType && (
                                                    <div className="mt-3 pt-3 border-t border-border/20">
                                                        <DataRenderer data={message.data} type={message.dataType} />
                                                    </div>
                                                )}

                                                <p className={`text-[10px] sm:text-xs mt-2 font-medium opacity-70 ${message.sender === 'user'
                                                    ? 'text-primary-foreground'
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
                                        <div className="flex items-start gap-3">
                                            <Avatar className="h-8 w-8 hidden sm:block mt-1">
                                                <AvatarFallback className={expert ? "bg-blue-600 text-white" : "bg-primary text-primary-foreground"}>
                                                    {expert ? <User className="h-4 w-4" /> : <Bot className="h-4 w-4" />}
                                                </AvatarFallback>
                                            </Avatar>
                                            <div className="bg-card border border-border/50 rounded-2xl rounded-tl-none p-4 shadow-sm">
                                                <div className="flex space-x-1.5">
                                                    <div className="w-2 h-2 bg-primary/40 rounded-full animate-bounce"></div>
                                                    <div className="w-2 h-2 bg-primary/40 rounded-full animate-bounce" style={{ animationDelay: '0.1s' }}></div>
                                                    <div className="w-2 h-2 bg-primary/40 rounded-full animate-bounce" style={{ animationDelay: '0.2s' }}></div>
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                )}

                                <div ref={messagesEndRef} />
                            </div>
                        </ScrollArea>

                        {/* Inline suggestions for compact layout */}
                        {layout === 'compact' && suggestions && suggestions.length > 0 && (
                            <div className="p-4 border-t border-border bg-background/80 backdrop-blur-sm">
                                <p className="text-xs font-semibold text-muted-foreground mb-3 uppercase tracking-wider">Suggestions</p>
                                <div className="flex flex-wrap gap-2">
                                    {suggestions.map((suggestion, index) => (
                                        <Button
                                            key={index}
                                            variant="outline"
                                            size="sm"
                                            className="rounded-full text-xs h-8 bg-background hover:bg-primary/5 hover:text-primary hover:border-primary/30 transition-all"
                                            onClick={() => handleSuggestionClick(suggestion)}
                                        >
                                            {suggestion}
                                        </Button>
                                    ))}
                                </div>
                            </div>
                        )}

                        <div className="p-4 border-t border-border bg-background">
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

            {/* Sidebar with suggestions - Hidden if layout is compact */}
            {layout === 'sidebar' && suggestions && suggestions.length > 0 && (
                <div className="hidden lg:block w-80">
                    <Card>
                        <CardHeader>
                            <CardTitle className="flex items-center gap-2">
                                <Sparkles className="h-5 w-5" />
                                Suggestions
                            </CardTitle>
                        </CardHeader>
                        <CardContent className="space-y-2">
                            {suggestions.map((suggestion, index) => (
                                <Button
                                    key={index}
                                    variant="outline"
                                    className="w-full justify-start text-left h-auto p-3 whitespace-normal"
                                    onClick={() => handleSuggestionClick(suggestion)}
                                >
                                    {suggestion}
                                </Button>
                            ))}
                        </CardContent>
                    </Card>

                    {mode === 'internal' && (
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
                                {expert && (
                                    <div className="flex justify-between items-center pt-2 border-t">
                                        <span className="text-sm text-muted-foreground">Support</span>
                                        <Badge className="bg-blue-100 text-blue-800">Expert assigné</Badge>
                                    </div>
                                )}
                            </CardContent>
                        </Card>
                    )}
                </div>
            )}
        </div>
    );
}
