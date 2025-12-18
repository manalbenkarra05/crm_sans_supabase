import React, { useState, useEffect, useRef } from 'react';
import { Button } from '@/components/ui/button';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Input } from '@/components/ui/input';
import { Avatar, AvatarFallback } from '@/components/ui/avatar';
import { ScrollArea } from '@/components/ui/scroll-area';
import { Send, User, CheckCircle, XCircle } from 'lucide-react';
import { useToast } from '@/hooks/use-toast';
import api from '@/lib/api';

interface ChatMessage {
    id: string;
    text: string;
    senderType: 'client' | 'bot' | 'agent';
    createdAt: string;
    senderName: string;
}

interface SupportChatProps {
    sessionId: string;
    customerName: string;
    onClose: () => void;
}

export function SupportChat({ sessionId, customerName, onClose }: SupportChatProps) {
    const [messages, setMessages] = useState<ChatMessage[]>([]);
    const [inputValue, setInputValue] = useState('');
    const messagesEndRef = useRef<HTMLDivElement>(null);
    const { toast } = useToast();

    const fetchMessages = async () => {
        try {
            const res = await api.get(`/api/support/session/${sessionId}/messages`);
            setMessages(res.data);
        } catch (error) {
            console.error("Erreur chargement messages", error);
        }
    };

    useEffect(() => {
        fetchMessages();
        const interval = setInterval(fetchMessages, 3000); // Poll every 3s
        return () => clearInterval(interval);
    }, [sessionId]);

    useEffect(() => {
        messagesEndRef.current?.scrollIntoView({ behavior: 'smooth' });
    }, [messages]);

    const handleSendMessage = async () => {
        if (!inputValue.trim()) return;

        try {
            await api.post(`/api/support/session/${sessionId}/message`, {
                Message: inputValue
            });
            setInputValue('');
            fetchMessages();
        } catch (error) {
            toast({
                title: "Erreur",
                description: "Impossible d'envoyer le message",
                variant: "destructive"
            });
        }
    };

    const handleCloseSession = async () => {
        try {
            await api.post(`/api/support/close/${sessionId}`);
            toast({
                title: "Session terminée",
                description: "La conversation a été clôturée."
            });
            onClose();
        } catch (error) {
            toast({
                title: "Erreur",
                description: "Impossible de fermer la session",
                variant: "destructive"
            });
        }
    };

    return (
        <Card className="h-full flex flex-col border-0 shadow-none sm:border sm:shadow-sm">
            <CardHeader className="border-b py-3 flex flex-row justify-between items-center">
                <div className="flex items-center gap-3">
                    <Avatar>
                        <AvatarFallback className="bg-primary text-primary-foreground">
                            {customerName.charAt(0)}
                        </AvatarFallback>
                    </Avatar>
                    <div>
                        <CardTitle className="text-base">{customerName}</CardTitle>
                        <p className="text-xs text-green-600 flex items-center gap-1">
                            <span className="w-2 h-2 bg-green-500 rounded-full animate-pulse"></span>
                            En direct
                        </p>
                    </div>
                </div>
                <Button variant="destructive" size="sm" onClick={handleCloseSession}>
                    <XCircle className="w-4 h-4 mr-2" />
                    Terminer
                </Button>
            </CardHeader>

            <CardContent className="flex-1 flex flex-col p-0 overflow-hidden">
                <ScrollArea className="flex-1 p-4">
                    <div className="space-y-4">
                        {messages.map((msg) => (
                            <div
                                key={msg.id}
                                className={`flex ${msg.senderType === 'agent' ? 'justify-end' : 'justify-start'}`}
                            >
                                <div className={`flex flex-col max-w-[80%] ${msg.senderType === 'agent' ? 'items-end' : 'items-start'}`}>
                                    <div className={`rounded-lg p-3 ${msg.senderType === 'agent'
                                        ? 'bg-primary text-primary-foreground'
                                        : (msg.senderType === 'bot' ? 'bg-muted text-muted-foreground text-xs italic text-center w-full' : 'bg-muted')
                                        }`}>
                                        <p className="text-sm whitespace-pre-wrap">{msg.text}</p>
                                    </div>
                                    <span className="text-[10px] text-muted-foreground mt-1">
                                        {new Date(msg.createdAt).toLocaleTimeString()}
                                    </span>
                                </div>
                            </div>
                        ))}
                        <div ref={messagesEndRef} />
                    </div>
                </ScrollArea>

                <div className="p-3 border-t bg-background flex gap-2">
                    <Input
                        placeholder="Votre réponse..."
                        value={inputValue}
                        onChange={(e) => setInputValue(e.target.value)}
                        onKeyPress={(e) => e.key === 'Enter' && handleSendMessage()}
                    />
                    <Button onClick={handleSendMessage} disabled={!inputValue.trim()}>
                        <Send className="h-4 w-4" />
                    </Button>
                </div>
            </CardContent>
        </Card>
    );
}
