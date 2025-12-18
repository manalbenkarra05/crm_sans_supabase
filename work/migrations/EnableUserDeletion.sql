-- Migration: Enable User Physical Deletion
-- Date: 2025-11-19
-- Description: Configure les contraintes de clés étrangères pour permettre la suppression physique des utilisateurs
-- Note: Certaines tables utilisent ON DELETE CASCADE, d'autres ON DELETE SET NULL selon la logique métier

-- Vérifier et ajuster les contraintes pour contacts.owner_id
-- Si la contrainte existe déjà avec CASCADE, on la garde
-- Sinon, on la modifie pour permettre la suppression
DO $$
BEGIN
    -- Vérifier si la contrainte existe
    IF EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'contacts_owner_id_fkey' 
        AND conrelid = 'public.contacts'::regclass
    ) THEN
        -- Supprimer l'ancienne contrainte
        ALTER TABLE public.contacts DROP CONSTRAINT contacts_owner_id_fkey;
    END IF;
    
    -- Recréer avec CASCADE pour supprimer les contacts si l'utilisateur est supprimé
    ALTER TABLE public.contacts
    ADD CONSTRAINT contacts_owner_id_fkey 
    FOREIGN KEY (owner_id) 
    REFERENCES public.app_user(id) 
    ON DELETE CASCADE;
END $$;

-- Vérifier et ajuster les contraintes pour product.owner_id
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'product_owner_id_fkey' 
        AND conrelid = 'public.product'::regclass
    ) THEN
        ALTER TABLE public.product DROP CONSTRAINT product_owner_id_fkey;
    END IF;
    
    ALTER TABLE public.product
    ADD CONSTRAINT product_owner_id_fkey 
    FOREIGN KEY (owner_id) 
    REFERENCES public.app_user(id) 
    ON DELETE CASCADE;
END $$;

-- Vérifier et ajuster les contraintes pour orders.created_by
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'orders_created_by_fkey' 
        AND conrelid = 'public.orders'::regclass
    ) THEN
        ALTER TABLE public.orders DROP CONSTRAINT orders_created_by_fkey;
    END IF;
    
    ALTER TABLE public.orders
    ADD CONSTRAINT orders_created_by_fkey 
    FOREIGN KEY (created_by) 
    REFERENCES public.app_user(id) 
    ON DELETE CASCADE;
END $$;

-- Pour les autres tables, on utilise SET NULL pour préserver les données historiques
-- deal.owner_id - SET NULL pour préserver les deals
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'deal_owner_id_fkey' 
        AND conrelid = 'public.deal'::regclass
    ) THEN
        ALTER TABLE public.deal DROP CONSTRAINT deal_owner_id_fkey;
    END IF;
    
    ALTER TABLE public.deal
    ADD CONSTRAINT deal_owner_id_fkey 
    FOREIGN KEY (owner_id) 
    REFERENCES public.app_user(id) 
    ON DELETE SET NULL;
END $$;

-- interaction.created_by - SET NULL
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'interaction_created_by_fkey' 
        AND conrelid = 'public.interaction'::regclass
    ) THEN
        ALTER TABLE public.interaction DROP CONSTRAINT interaction_created_by_fkey;
    END IF;
    
    ALTER TABLE public.interaction
    ADD CONSTRAINT interaction_created_by_fkey 
    FOREIGN KEY (created_by) 
    REFERENCES public.app_user(id) 
    ON DELETE SET NULL;
END $$;

-- message.author_id - SET NULL
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'message_author_id_fkey' 
        AND conrelid = 'public.message'::regclass
    ) THEN
        ALTER TABLE public.message DROP CONSTRAINT message_author_id_fkey;
    END IF;
    
    ALTER TABLE public.message
    ADD CONSTRAINT message_author_id_fkey 
    FOREIGN KEY (author_id) 
    REFERENCES public.app_user(id) 
    ON DELETE SET NULL;
END $$;

-- objective.created_by - SET NULL
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'objective_created_by_fkey' 
        AND conrelid = 'public.objective'::regclass
    ) THEN
        ALTER TABLE public.objective DROP CONSTRAINT objective_created_by_fkey;
    END IF;
    
    ALTER TABLE public.objective
    ADD CONSTRAINT objective_created_by_fkey 
    FOREIGN KEY (created_by) 
    REFERENCES public.app_user(id) 
    ON DELETE SET NULL;
END $$;

-- reminder.created_by - SET NULL
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'reminder_created_by_fkey' 
        AND conrelid = 'public.reminder'::regclass
    ) THEN
        ALTER TABLE public.reminder DROP CONSTRAINT reminder_created_by_fkey;
    END IF;
    
    ALTER TABLE public.reminder
    ADD CONSTRAINT reminder_created_by_fkey 
    FOREIGN KEY (created_by) 
    REFERENCES public.app_user(id) 
    ON DELETE SET NULL;
END $$;

-- reminder.assigned_to - SET NULL
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'reminder_assigned_to_fkey' 
        AND conrelid = 'public.reminder'::regclass
    ) THEN
        ALTER TABLE public.reminder DROP CONSTRAINT reminder_assigned_to_fkey;
    END IF;
    
    ALTER TABLE public.reminder
    ADD CONSTRAINT reminder_assigned_to_fkey 
    FOREIGN KEY (assigned_to) 
    REFERENCES public.app_user(id) 
    ON DELETE SET NULL;
END $$;

-- note.created_by - SET NULL
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'note_created_by_fkey' 
        AND conrelid = 'public.note'::regclass
    ) THEN
        ALTER TABLE public.note DROP CONSTRAINT note_created_by_fkey;
    END IF;
    
    ALTER TABLE public.note
    ADD CONSTRAINT note_created_by_fkey 
    FOREIGN KEY (created_by) 
    REFERENCES public.app_user(id) 
    ON DELETE SET NULL;
END $$;

-- app_group.created_by - SET NULL
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'app_group_created_by_fkey' 
        AND conrelid = 'public.app_group'::regclass
    ) THEN
        ALTER TABLE public.app_group DROP CONSTRAINT app_group_created_by_fkey;
    END IF;
    
    ALTER TABLE public.app_group
    ADD CONSTRAINT app_group_created_by_fkey 
    FOREIGN KEY (created_by) 
    REFERENCES public.app_user(id) 
    ON DELETE SET NULL;
END $$;

-- user_role.user_id - CASCADE (supprimer les rôles si l'utilisateur est supprimé)
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'user_role_user_id_fkey' 
        AND conrelid = 'public.user_role'::regclass
    ) THEN
        ALTER TABLE public.user_role DROP CONSTRAINT user_role_user_id_fkey;
    END IF;
    
    ALTER TABLE public.user_role
    ADD CONSTRAINT user_role_user_id_fkey 
    FOREIGN KEY (user_id) 
    REFERENCES public.app_user(id) 
    ON DELETE CASCADE;
END $$;

-- group_member.user_id - CASCADE
DO $$
BEGIN
    IF EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'group_member_user_id_fkey' 
        AND conrelid = 'public.group_member'::regclass
    ) THEN
        ALTER TABLE public.group_member DROP CONSTRAINT group_member_user_id_fkey;
    END IF;
    
    ALTER TABLE public.group_member
    ADD CONSTRAINT group_member_user_id_fkey 
    FOREIGN KEY (user_id) 
    REFERENCES public.app_user(id) 
    ON DELETE CASCADE;
END $$;

-- Commentaire final
COMMENT ON TABLE public.app_user IS 'Table des utilisateurs. La suppression physique est maintenant possible avec gestion appropriée des contraintes de clés étrangères.';

