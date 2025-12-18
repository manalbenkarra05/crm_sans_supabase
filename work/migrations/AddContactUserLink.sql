-- Migration: Add Contact-User Link Table
-- Date: 2025-01-XX
-- Description: 
--   Crée une table de liaison entre les contacts et les utilisateurs
--   pour permettre aux contacts d'interagir avec le système

-- ============================================
-- 1. Créer la table contact_user_link
-- ============================================

CREATE TABLE IF NOT EXISTS public.contact_user_link (
    contact_id uuid NOT NULL,
    user_id uuid NOT NULL,
    linked_at timestamp with time zone DEFAULT now() NOT NULL,
    linked_by uuid, -- Utilisateur qui a créé le lien
    
    CONSTRAINT pk_contact_user_link PRIMARY KEY (contact_id, user_id),
    CONSTRAINT fk_contact_user_link_contact 
        FOREIGN KEY (contact_id) 
        REFERENCES public.contacts(id) 
        ON DELETE CASCADE,
    CONSTRAINT fk_contact_user_link_user 
        FOREIGN KEY (user_id) 
        REFERENCES public.app_user(id) 
        ON DELETE CASCADE,
    CONSTRAINT fk_contact_user_link_linked_by 
        FOREIGN KEY (linked_by) 
        REFERENCES public.app_user(id)
);

-- Index pour améliorer les performances
CREATE INDEX IF NOT EXISTS ix_contact_user_link_user_id 
    ON public.contact_user_link(user_id);

CREATE INDEX IF NOT EXISTS ix_contact_user_link_contact_id 
    ON public.contact_user_link(contact_id);

-- ============================================
-- 2. Ajouter une colonne user_id optionnelle à contacts
-- ============================================

-- Cette colonne permet de stocker directement l'ID de l'utilisateur si le contact est un utilisateur
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_schema = 'public' 
        AND table_name = 'contacts' 
        AND column_name = 'user_id'
    ) THEN
        ALTER TABLE public.contacts 
        ADD COLUMN user_id uuid;
        
        -- Ajouter la contrainte de clé étrangère
        ALTER TABLE public.contacts
        ADD CONSTRAINT fk_contacts_user_id 
        FOREIGN KEY (user_id) 
        REFERENCES public.app_user(id);
        
        -- Index
        CREATE INDEX IF NOT EXISTS ix_contacts_user_id 
        ON public.contacts(user_id);
    END IF;
END $$;

-- ============================================
-- 3. Commentaires
-- ============================================

COMMENT ON TABLE public.contact_user_link IS 
'Table de liaison entre les contacts et les utilisateurs. Permet de lier un contact à un utilisateur pour permettre les interactions.';

COMMENT ON COLUMN public.contact_user_link.linked_at IS 
'Date et heure à laquelle le lien a été créé';

COMMENT ON COLUMN public.contact_user_link.linked_by IS 
'Utilisateur qui a créé le lien entre le contact et l''utilisateur';

COMMENT ON COLUMN public.contacts.user_id IS 
'ID de l''utilisateur si ce contact est également un utilisateur du système';

