import React, { useState, useEffect } from 'react';
import { Card, CardContent, CardHeader, CardTitle } from '@/components/ui/card';
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from '@/components/ui/table';
import { Badge } from '@/components/ui/badge';
import { Star, MessageCircleQuestion } from 'lucide-react';
import api from '@/lib/api';

interface Feedback {
    id: string;
    rating: number;
    comment: string;
    createdAt: string;
    pageUrl: string;
    userAgent: string;
    userName?: string;
    userEmail?: string;
}

export default function AdminFeedbacks() {
    const [feedbacks, setFeedbacks] = useState<Feedback[]>([]);
    const [isLoading, setIsLoading] = useState(true);

    useEffect(() => {
        const fetchFeedbacks = async () => {
            try {
                const res = await api.get('/api/system-feedback');
                setFeedbacks(res.data);
            } catch (error) {
                console.error("Erreur chargement feedbacks", error);
            } finally {
                setIsLoading(false);
            }
        };
        fetchFeedbacks();
    }, []);

    const renderStars = (rating: number) => {
        return (
            <div className="flex gap-0.5">
                {[1, 2, 3, 4, 5].map((star) => (
                    <Star
                        key={star}
                        className={`w-4 h-4 ${star <= rating ? 'fill-yellow-400 text-yellow-400' : 'text-gray-300'}`}
                    />
                ))}
            </div>
        );
    };

    return (
        <div className="p-6 space-y-6">
            <div className="flex items-center gap-3">
                <div className="p-2 bg-primary/10 rounded-lg">
                    <MessageCircleQuestion className="w-6 h-6 text-primary" />
                </div>
                <div>
                    <h1 className="text-2xl font-bold tracking-tight">Avis Utilisateurs</h1>
                    <p className="text-muted-foreground">
                        Consultez les retours des utilisateurs externes sur l'application.
                    </p>
                </div>
            </div>

            <Card>
                <CardHeader>
                    <CardTitle>Derniers avis reçus</CardTitle>
                </CardHeader>
                <CardContent>
                    {isLoading ? (
                        <div className="text-center py-8">Chargement...</div>
                    ) : feedbacks.length === 0 ? (
                        <div className="text-center py-8 text-muted-foreground">Aucun avis pour le moment.</div>
                    ) : (
                        <Table>
                            <TableHeader>
                                <TableRow>
                                    <TableHead>Date</TableHead>
                                    <TableHead>Utilisateur</TableHead>
                                    <TableHead>Note</TableHead>
                                    <TableHead>Commentaire</TableHead>
                                    <TableHead>Page</TableHead>
                                </TableRow>
                            </TableHeader>
                            <TableBody>
                                {feedbacks.map((feedback) => (
                                    <TableRow key={feedback.id}>
                                        <TableCell className="whitespace-nowrap text-muted-foreground text-xs">
                                            {new Date(feedback.createdAt).toLocaleDateString()} <br />
                                            {new Date(feedback.createdAt).toLocaleTimeString()}
                                        </TableCell>
                                        <TableCell>
                                            <div className="flex flex-col">
                                                <span className="font-medium">{feedback.userName || 'Anonyme'}</span>
                                                <span className="text-xs text-muted-foreground">{feedback.userEmail}</span>
                                            </div>
                                        </TableCell>
                                        <TableCell>{renderStars(feedback.rating)}</TableCell>
                                        <TableCell className="max-w-md">
                                            <p className="text-sm">{feedback.comment}</p>
                                        </TableCell>
                                        <TableCell>
                                            <Badge variant="outline" className="font-mono text-[10px]">
                                                {feedback.pageUrl?.split('/').pop() || 'Home'}
                                            </Badge>
                                        </TableCell>
                                    </TableRow>
                                ))}
                            </TableBody>
                        </Table>
                    )}
                </CardContent>
            </Card>
        </div>
    );
}
