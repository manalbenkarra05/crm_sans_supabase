import React, { useState } from 'react';
import { Button } from '@/components/ui/button';
import {
    Dialog,
    DialogContent,
    DialogDescription,
    DialogFooter,
    DialogHeader,
    DialogTitle,
    DialogTrigger,
} from '@/components/ui/dialog';
import { Textarea } from '@/components/ui/textarea';
import { Label } from '@/components/ui/label';
import { Star, MessageSquarePlus } from 'lucide-react';
import { useToast } from '@/hooks/use-toast';
import api from '@/lib/api';

export function FeedbackDialog() {
    const [open, setOpen] = useState(false);
    const [rating, setRating] = useState(0);
    const [comment, setComment] = useState('');
    const [isSubmitting, setIsSubmitting] = useState(false);
    const { toast } = useToast();

    const handleSubmit = async () => {
        if (rating === 0) {
            toast({
                title: "Note requise",
                description: "Veuillez sélectionner une note.",
                variant: "destructive"
            });
            return;
        }

        setIsSubmitting(true);
        try {
            await api.post('/api/system-feedback', {
                rating,
                comment,
                pageUrl: window.location.pathname
            });

            toast({
                title: "Merci !",
                description: "Votre avis a bien été enregistré.",
            });
            setOpen(false);
            setRating(0);
            setComment('');
        } catch (error) {
            console.error('Error submitting feedback:', error);
            toast({
                title: "Erreur",
                description: "Impossible d'envoyer votre avis pour le moment.",
                variant: "destructive"
            });
        } finally {
            setIsSubmitting(false);
        }
    };

    return (
        <Dialog open={open} onOpenChange={setOpen}>
            <DialogTrigger asChild>
                <Button variant="outline" size="sm" className="gap-2">
                    <MessageSquarePlus className="h-4 w-4" />
                    Donner mon avis
                </Button>
            </DialogTrigger>
            <DialogContent className="sm:max-w-[425px]">
                <DialogHeader>
                    <DialogTitle>Votre avis nous intéresse</DialogTitle>
                    <DialogDescription>
                        Aidez-nous à améliorer le CRM en partageant votre expérience.
                    </DialogDescription>
                </DialogHeader>
                <div className="grid gap-4 py-4">
                    <div className="flex flex-col gap-2">
                        <Label>Note globale</Label>
                        <div className="flex gap-1">
                            {[1, 2, 3, 4, 5].map((star) => (
                                <button
                                    key={star}
                                    onClick={() => setRating(star)}
                                    className={`p-1 hover:scale-110 transition-transform ${rating >= star ? 'text-yellow-500' : 'text-muted-foreground/30'
                                        }`}
                                >
                                    <Star className="h-8 w-8 fill-current" />
                                </button>
                            ))}
                        </div>
                    </div>
                    <div className="flex flex-col gap-2">
                        <Label htmlFor="comment">Commentaire (optionnel)</Label>
                        <Textarea
                            id="comment"
                            placeholder="Dites-nous ce que vous pensez..."
                            value={comment}
                            onChange={(e) => setComment(e.target.value)}
                            className="h-24"
                        />
                    </div>
                </div>
                <DialogFooter>
                    <Button variant="outline" onClick={() => setOpen(false)}>Annuler</Button>
                    <Button onClick={handleSubmit} disabled={isSubmitting}>
                        {isSubmitting ? "Envoi..." : "Envoyer"}
                    </Button>
                </DialogFooter>
            </DialogContent>
        </Dialog>
    );
}
