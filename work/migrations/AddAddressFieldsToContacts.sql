-- Migration: Add Address Fields to Contacts Table
-- Date: 2025-11-19
-- Description: Ajoute les champs d'adresse manquants dans la table contacts selon le cahier des charges

-- Ajouter les colonnes d'adresse à la table contacts
ALTER TABLE public.contacts
ADD COLUMN IF NOT EXISTS address_line1 text,
ADD COLUMN IF NOT EXISTS address_line2 text,
ADD COLUMN IF NOT EXISTS city text,
ADD COLUMN IF NOT EXISTS postal_code text,
ADD COLUMN IF NOT EXISTS country text;

-- Commentaires pour documentation
COMMENT ON COLUMN public.contacts.address_line1 IS 'Première ligne d''adresse (rue, numéro)';
COMMENT ON COLUMN public.contacts.address_line2 IS 'Deuxième ligne d''adresse (complément)';
COMMENT ON COLUMN public.contacts.city IS 'Ville';
COMMENT ON COLUMN public.contacts.postal_code IS 'Code postal';
COMMENT ON COLUMN public.contacts.country IS 'Pays';

