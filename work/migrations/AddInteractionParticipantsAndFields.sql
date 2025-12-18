-- Migration: Add Interaction Participants and Additional Fields
-- Date: 2025-01-XX
-- Description: 
--   1. Vérifie et ajoute les colonnes subject et occurred_at à la table interaction (si nécessaire)
--   2. Vérifie et crée la table interaction_participant (si nécessaire)
--   3. Crée les index nécessaires pour améliorer les performances
--   4. Configure les politiques RLS (Row Level Security)
--   5. Migre les données existantes

-- ============================================
-- 1. Vérifier et ajouter les colonnes à la table interaction
-- ============================================

-- La colonne subject existe déjà dans votre base, mais on vérifie quand même
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_schema = 'public' 
        AND table_name = 'interaction' 
        AND column_name = 'subject'
    ) THEN
        ALTER TABLE public.interaction 
        ADD COLUMN subject text;
    END IF;
END $$;

-- La colonne occurred_at existe déjà dans votre base, mais on vérifie quand même
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_schema = 'public' 
        AND table_name = 'interaction' 
        AND column_name = 'occurred_at'
    ) THEN
        ALTER TABLE public.interaction 
        ADD COLUMN occurred_at timestamp with time zone DEFAULT now();
    END IF;
END $$;

-- ============================================
-- 2. Vérifier et créer la table interaction_participant
-- ============================================

-- La table existe déjà, mais on vérifie les contraintes de clés étrangères
DO $$
BEGIN
    -- Vérifier si la contrainte de clé primaire existe
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'interaction_participant_pkey'
    ) THEN
        ALTER TABLE public.interaction_participant
        ADD CONSTRAINT interaction_participant_pkey 
        PRIMARY KEY (interaction_id, user_id);
    END IF;

    -- Vérifier si la contrainte FK vers interaction existe
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'interaction_participant_interaction_id_fkey'
    ) THEN
        ALTER TABLE public.interaction_participant
        ADD CONSTRAINT interaction_participant_interaction_id_fkey 
        FOREIGN KEY (interaction_id) 
        REFERENCES public.interaction(id) 
        ON DELETE CASCADE;
    END IF;

    -- Vérifier si la contrainte FK vers app_user existe
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'interaction_participant_user_id_fkey'
    ) THEN
        ALTER TABLE public.interaction_participant
        ADD CONSTRAINT interaction_participant_user_id_fkey 
        FOREIGN KEY (user_id) 
        REFERENCES public.app_user(id) 
        ON DELETE CASCADE;
    END IF;
END $$;

-- ============================================
-- 3. Créer les index pour améliorer les performances
-- ============================================

-- Index sur user_id pour les requêtes de filtrage par participant
CREATE INDEX IF NOT EXISTS ix_interaction_participant_user_id 
    ON public.interaction_participant(user_id);

-- Index sur interaction_id (déjà couvert par la clé primaire, mais utile pour les jointures)
CREATE INDEX IF NOT EXISTS ix_interaction_participant_interaction_id 
    ON public.interaction_participant(interaction_id);

-- Index sur occurred_at pour le tri chronologique
CREATE INDEX IF NOT EXISTS ix_interaction_occurred_at 
    ON public.interaction(occurred_at);

-- Index sur subject pour les recherches textuelles (optionnel, seulement si subject n'est pas null)
CREATE INDEX IF NOT EXISTS ix_interaction_subject 
    ON public.interaction(subject) 
    WHERE subject IS NOT NULL;

-- ============================================
-- 4. Activer Row Level Security (RLS) si nécessaire
-- ============================================
-- Note: RLS est désactivé par défaut car le rôle "authenticated" n'existe pas
-- dans PostgreSQL standard. Si vous utilisez Supabase, décommentez cette section
-- et créez d'abord le rôle authenticated si nécessaire.

-- Pour PostgreSQL standard, on laisse RLS désactivé et la sécurité est gérée
-- au niveau de l'application (via les services C#)

-- Si vous utilisez Supabase, décommentez les lignes suivantes :
/*
-- Activer RLS sur la table interaction_participant
ALTER TABLE public.interaction_participant ENABLE ROW LEVEL SECURITY;

-- Supprimer les politiques existantes si elles existent (pour éviter les doublons)
DROP POLICY IF EXISTS "Users can view participants of their interactions" ON public.interaction_participant;
DROP POLICY IF EXISTS "Creators and admins can add participants" ON public.interaction_participant;
DROP POLICY IF EXISTS "Creators and admins can update participants" ON public.interaction_participant;
DROP POLICY IF EXISTS "Creators and admins can delete participants" ON public.interaction_participant;

-- Politique pour permettre aux utilisateurs de voir les participants des interactions auxquelles ils participent
CREATE POLICY "Users can view participants of their interactions"
ON public.interaction_participant
FOR SELECT
TO authenticated
USING (
    user_id = auth.uid() OR
    interaction_id IN (
        SELECT interaction_id 
        FROM public.interaction_participant 
        WHERE user_id = auth.uid()
    ) OR
    interaction_id IN (
        SELECT id 
        FROM public.interaction 
        WHERE created_by = auth.uid()
    ) OR
    interaction_id IN (
        SELECT i.id 
        FROM public.interaction i
        INNER JOIN public.group_member gm ON i.group_id = gm.group_id
        WHERE gm.user_id = auth.uid()
    )
);

-- Politique pour permettre aux créateurs d'interactions et aux admins d'ajouter des participants
CREATE POLICY "Creators and admins can add participants"
ON public.interaction_participant
FOR INSERT
TO authenticated
WITH CHECK (
    interaction_id IN (
        SELECT id 
        FROM public.interaction 
        WHERE created_by = auth.uid()
    ) OR
    EXISTS (
        SELECT 1 
        FROM public.app_user u
        INNER JOIN public.user_role ur ON u.id = ur.user_id
        INNER JOIN public.app_role r ON ur.role_id = r.id
        WHERE u.id = auth.uid() AND r.name = 'admin'
    )
);

-- Politique pour permettre aux créateurs d'interactions et aux admins de modifier les participants
CREATE POLICY "Creators and admins can update participants"
ON public.interaction_participant
FOR UPDATE
TO authenticated
USING (
    interaction_id IN (
        SELECT id 
        FROM public.interaction 
        WHERE created_by = auth.uid()
    ) OR
    EXISTS (
        SELECT 1 
        FROM public.app_user u
        INNER JOIN public.user_role ur ON u.id = ur.user_id
        INNER JOIN public.app_role r ON ur.role_id = r.id
        WHERE u.id = auth.uid() AND r.name = 'admin'
    )
);

-- Politique pour permettre aux créateurs d'interactions et aux admins de supprimer des participants
CREATE POLICY "Creators and admins can delete participants"
ON public.interaction_participant
FOR DELETE
TO authenticated
USING (
    interaction_id IN (
        SELECT id 
        FROM public.interaction 
        WHERE created_by = auth.uid()
    ) OR
    EXISTS (
        SELECT 1 
        FROM public.app_user u
        INNER JOIN public.user_role ur ON u.id = ur.user_id
        INNER JOIN public.app_role r ON ur.role_id = r.id
        WHERE u.id = auth.uid() AND r.name = 'admin'
    )
);
*/

-- ============================================
-- 5. Migrer les données existantes
-- ============================================

-- Ajouter le créateur comme participant "organizer" pour toutes les interactions existantes
-- qui n'ont pas encore de participants
INSERT INTO public.interaction_participant (interaction_id, user_id, participant_role, added_at)
SELECT 
    i.id AS interaction_id,
    i.created_by AS user_id,
    'organizer' AS participant_role,
    COALESCE(i.occurred_at, i.created_at) AS added_at
FROM public.interaction i
WHERE i.created_by IS NOT NULL
  AND NOT EXISTS (
    SELECT 1 
    FROM public.interaction_participant ip 
    WHERE ip.interaction_id = i.id AND ip.user_id = i.created_by
  )
ON CONFLICT (interaction_id, user_id) DO NOTHING;

-- Pour les interactions de type "meeting" avec un groupe, ajouter tous les membres du groupe comme participants
INSERT INTO public.interaction_participant (interaction_id, user_id, participant_role, added_at)
SELECT DISTINCT
    i.id AS interaction_id,
    gm.user_id,
    CASE 
        WHEN gm.user_id = i.created_by THEN 'organizer'
        WHEN gm.role_in_group IN ('owner', 'admin') THEN 'admin'
        ELSE 'attendee'
    END AS participant_role,
    COALESCE(i.occurred_at, i.created_at) AS added_at
FROM public.interaction i
INNER JOIN public.interaction_type_link itl ON i.id = itl.interaction_id
INNER JOIN public.interaction_type it ON itl.interaction_type_id = it.id
INNER JOIN public.group_member gm ON i.group_id = gm.group_id
WHERE it.code = 'meeting'
  AND i.group_id IS NOT NULL
  AND i.created_by IS NOT NULL
  AND NOT EXISTS (
    SELECT 1 
    FROM public.interaction_participant ip 
    WHERE ip.interaction_id = i.id AND ip.user_id = gm.user_id
  )
ON CONFLICT (interaction_id, user_id) DO NOTHING;

-- ============================================
-- 6. Commentaires pour la documentation
-- ============================================

COMMENT ON TABLE public.interaction_participant IS 
'Table de liaison entre les interactions et les utilisateurs participants. Permet de gérer qui participe à chaque interaction (appels, emails, réunions, etc.)';

COMMENT ON COLUMN public.interaction_participant.participant_role IS 
'Rôle du participant: organizer (créateur/organisateur), attendee (participant), admin (administrateur du groupe)';

COMMENT ON COLUMN public.interaction.subject IS 
'Sujet de l''interaction (ex: sujet d''un email, titre d''une réunion)';

COMMENT ON COLUMN public.interaction.occurred_at IS 
'Date et heure à laquelle l''interaction s''est réellement produite (peut différer de created_at)';
