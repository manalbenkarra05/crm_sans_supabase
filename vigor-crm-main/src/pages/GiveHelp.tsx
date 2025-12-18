import React, { useState, useEffect } from 'react';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { ScrollArea } from '@/components/ui/scroll-area';
import { MessageSquare, Clock, User, ArrowRight } from 'lucide-react';
import api from '@/lib/api';
import { useToast } from '@/hooks/use-toast';
import { SupportChat } from '@/components/Support/SupportChat';

interface PendingSession {
    id: string;
    customerId: string;
    customerName: string;
    lastMessage: string;
    createdAt: string;
}

export default function GiveHelp() {
    const [pendingSessions, setPendingSessions] = useState<PendingSession[]>([]);
    const [activeSession, setActiveSession] = useState<PendingSession | null>(() => {
        const saved = localStorage.getItem('support_active_session');
        return saved ? JSON.parse(saved) : null;
    });
    const [myActiveSessions, setMyActiveSessions] = useState<PendingSession[]>([]);
    const { toast } = useToast();
    const previousCountRef = React.useRef(0);

    useEffect(() => {
        if (activeSession) {
            localStorage.setItem('support_active_session', JSON.stringify(activeSession));
        } else {
            localStorage.removeItem('support_active_session');
        }
    }, [activeSession]);

    const fetchActive = async () => {
        try {
            const res = await api.get('/api/support/active');
            setMyActiveSessions(res.data);

            // Auto-restore if only one active session and none currently selected
            if (!activeSession && res.data.length === 1) {
                setActiveSession(res.data[0]);
            }
        } catch (error) {
            console.error("Erreur chargement sessions actives", error);
        }
    };

    const fetchPending = async () => {
        try {
            const res = await api.get('/api/support/pending');
            const newSessions = res.data;
            setPendingSessions(newSessions);

            if (newSessions.length > previousCountRef.current) {
                toast({
                    title: "Nouvelle demande d'aide !",
                    description: "Un utilisateur externe a besoin d'assistance.",
                    duration: 5000,
                });
            }
            previousCountRef.current = newSessions.length;
        } catch (error) {
            console.error("Erreur chargement sessions", error);
        }
    };

    useEffect(() => {
        fetchPending();
        fetchActive();
        const interval = setInterval(() => {
            fetchPending();
            fetchActive();
        }, 5000);
        return () => clearInterval(interval);
    }, []);

    const handleAccept = async (session: PendingSession) => {
        try {
            await api.post(`/api/support/accept/${session.id}`);
            setActiveSession(session);
            fetchActive(); // Refresh active list
            toast({
                title: "Session acceptée",
                description: `Vous aidez maintenant ${session.customerName}`
            });
        } catch (error) {
            toast({
                title: "Erreur",
                description: "Impossible d'accepter la session (peut-être déjà prise ?)",
                variant: "destructive"
            });
            fetchPending();
        }
    };

    if (activeSession) {
        return (
            <div className="h-[calc(100vh-4rem)] p-4 md:p-6">
                <Button
                    variant="ghost"
                    onClick={() => {
                        setActiveSession(null);
                        fetchActive(); // Refresh when going back
                    }}
                    className="mb-4"
                >
                    ← Retour à la liste
                </Button>
                <div className="h-[calc(100%-3rem)]">
                    <SupportChat
                        sessionId={activeSession.id}
                        customerName={activeSession.customerName}
                        onClose={() => {
                            setActiveSession(null);
                            fetchPending();
                            fetchActive();
                        }}
                    />
                </div>
            </div>
        );
    }

    return (
        <div className="p-6 space-y-6">
            <div className="flex justify-between items-center">
                <div>
                    <h1 className="text-2xl font-bold tracking-tight">Centre d'Aide</h1>
                    <p className="text-muted-foreground">
                        Répondez aux demandes des utilisateurs externes.
                    </p>
                </div>
                <Badge variant="secondary" className="px-3 py-1 text-sm">
                    {pendingSessions.length} en attente
                </Badge>
            </div>

            {/* Active Sessions Section */}
            {myActiveSessions.length > 0 && (
                <div className="mb-8">
                    <h2 className="text-xl font-semibold mb-4 flex items-center gap-2">
                        <span className="w-2 h-2 bg-green-500 rounded-full animate-pulse"></span>
                        Mes conversations en cours
                    </h2>
                    <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
                        {myActiveSessions.map((session) => (
                            <Card key={session.id} className="border-green-200 bg-green-50/50 hover:shadow-md transition-shadow cursor-pointer" onClick={() => setActiveSession(session)}>
                                <CardHeader className="pb-3">
                                    <div className="flex justify-between items-start">
                                        <div className="flex items-center gap-2">
                                            <div className="w-8 h-8 rounded-full bg-green-100 flex items-center justify-center">
                                                <User className="w-4 h-4 text-green-700" />
                                            </div>
                                            <div>
                                                <CardTitle className="text-base">{session.customerName}</CardTitle>
                                                <CardDescription className="text-xs text-green-700">En cours</CardDescription>
                                            </div>
                                        </div>
                                    </div>
                                </CardHeader>
                                <CardContent>
                                    <Button className="w-full bg-green-600 hover:bg-green-700">
                                        Reprendre
                                        <ArrowRight className="w-4 h-4 ml-2" />
                                    </Button>
                                </CardContent>
                            </Card>
                        ))}
                    </div>
                </div>
            )}

            <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-3">
                {pendingSessions.length === 0 ? (
                    <div className="col-span-full flex flex-col items-center justify-center p-12 text-center border rounded-lg border-dashed bg-muted/30">
                        <div className="w-12 h-12 rounded-full bg-primary/10 flex items-center justify-center mb-4">
                            <MessageSquare className="w-6 h-6 text-primary" />
                        </div>
                        <h3 className="text-lg font-medium">Aucune demande en attente</h3>
                        <p className="text-muted-foreground mt-1">
                            Tout est calme pour le moment. Profitez-en !
                        </p>
                    </div>
                ) : (
                    pendingSessions.map((session) => (
                        <Card key={session.id} className="hover:shadow-md transition-shadow">
                            <CardHeader className="pb-3">
                                <div className="flex justify-between items-start">
                                    <div className="flex items-center gap-2">
                                        <div className="w-8 h-8 rounded-full bg-primary/10 flex items-center justify-center">
                                            <User className="w-4 h-4 text-primary" />
                                        </div>
                                        <div>
                                            <CardTitle className="text-base">{session.customerName}</CardTitle>
                                            <CardDescription className="text-xs flex items-center gap-1">
                                                <Clock className="w-3 h-3" />
                                                {new Date(session.createdAt).toLocaleTimeString()}
                                            </CardDescription>
                                        </div>
                                    </div>
                                </div>
                            </CardHeader>
                            <CardContent>
                                <div className="bg-muted/50 p-3 rounded-md mb-4 text-sm italic text-muted-foreground line-clamp-3">
                                    "{session.lastMessage}"
                                </div>
                                <Button className="w-full" onClick={() => handleAccept(session)}>
                                    Prendre en charge
                                    <ArrowRight className="w-4 h-4 ml-2" />
                                </Button>
                            </CardContent>
                        </Card>
                    ))
                )}
            </div>
        </div>
    );
}
