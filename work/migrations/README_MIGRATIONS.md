# Scripts de Migration - Ajout des Fonctionnalités Manquantes

## 📋 Résumé des Modifications

Ce dossier contient les scripts SQL nécessaires pour ajouter les fonctionnalités manquantes selon le cahier des charges.

---

## ✅ 1. Ajout des Champs d'Adresse aux Contacts

### Fichier: `AddAddressFieldsToContacts.sql`

**Description:** Ajoute les champs d'adresse manquants dans la table `contacts` selon le cahier des charges qui demande "nom, prénom, e-mail, téléphone, entreprise, **adresse**".

**Colonnes ajoutées:**
- `address_line1` (text) - Première ligne d'adresse (rue, numéro)
- `address_line2` (text) - Deuxième ligne d'adresse (complément)
- `city` (text) - Ville
- `postal_code` (text) - Code postal
- `country` (text) - Pays

**Instructions:**
```bash
psql -U votre_user -d dzcrm -f AddAddressFieldsToContacts.sql
```

**Impact:** Aucun impact sur les données existantes (colonnes NULL par défaut).

---

## ✅ 2. Activation de la Suppression Physique des Utilisateurs

### Fichier: `EnableUserDeletion.sql`

**Description:** Configure les contraintes de clés étrangères pour permettre la suppression physique des utilisateurs tout en préservant l'intégrité des données.

**Stratégie de suppression:**
- **CASCADE** (suppression en cascade):
  - `contacts.owner_id` → Supprime les contacts si l'utilisateur est supprimé
  - `product.owner_id` → Supprime les produits si l'utilisateur est supprimé
  - `orders.created_by` → Supprime les commandes si l'utilisateur est supprimé
  - `user_role.user_id` → Supprime les rôles associés
  - `group_member.user_id` → Supprime les membres des groupes

- **SET NULL** (préserve les données historiques):
  - `deal.owner_id` → Met NULL pour préserver les deals
  - `interaction.created_by` → Met NULL pour préserver l'historique
  - `message.author_id` → Met NULL pour préserver les messages
  - `objective.created_by` → Met NULL pour préserver les objectifs
  - `reminder.created_by` / `assigned_to` → Met NULL pour préserver les rappels
  - `note.created_by` → Met NULL pour préserver les notes
  - `app_group.created_by` → Met NULL pour préserver les groupes

**Instructions:**
```bash
psql -U votre_user -d dzcrm -f EnableUserDeletion.sql
```

**Sécurité:** Le code vérifie qu'on ne peut pas supprimer le dernier administrateur.

---

## 🔄 Ordre d'Exécution

1. **D'abord:** `AddAddressFieldsToContacts.sql`
2. **Ensuite:** `EnableUserDeletion.sql`

---

## 📝 Modifications du Code

### Entité Contact
- ✅ Ajout des propriétés: `AddressLine1`, `AddressLine2`, `City`, `PostalCode`, `Country`

### DTOs Contact
- ✅ `ContactDetails` inclut maintenant tous les champs d'adresse
- ✅ `ContactCreateRequest` accepte les champs d'adresse
- ✅ `ContactUpdateRequest` permet de modifier les champs d'adresse

### ContactsService
- ✅ `CreateAsync()` gère les champs d'adresse
- ✅ `UpdateAsync()` gère les champs d'adresse
- ✅ `ImportCsvAsync()` supporte l'import avec adresses
- ✅ `ExportCsvAsync()` exporte les adresses dans le CSV

### UsersService
- ✅ Ajout de `DeleteAsync()` avec protection contre la suppression du dernier admin

### UsersController
- ✅ Ajout de l'endpoint `DELETE /users/{id}` (réservé aux admins)

---

## 🧪 Tests Recommandés

### Après exécution de `AddAddressFieldsToContacts.sql`:
1. Créer un contact avec adresse complète
2. Modifier l'adresse d'un contact existant
3. Importer un CSV avec colonnes d'adresse
4. Exporter les contacts et vérifier que les adresses sont incluses

### Après exécution de `EnableUserDeletion.sql`:
1. Créer un utilisateur test
2. Créer des contacts/produits associés
3. Supprimer l'utilisateur et vérifier que les données associées sont bien gérées
4. Tenter de supprimer le dernier admin (doit échouer)

---

## ⚠️ Notes Importantes

1. **Sauvegarde:** Faites une sauvegarde de votre base de données avant d'exécuter les scripts
2. **Tests:** Testez d'abord sur un environnement de développement
3. **Rollback:** Les scripts utilisent `IF EXISTS` pour éviter les erreurs si exécutés plusieurs fois, mais il n'y a pas de script de rollback automatique

---

## 📞 Support

En cas de problème, vérifiez:
- Les logs PostgreSQL
- Les contraintes existantes avec: `\d+ table_name` dans psql
- Les erreurs de clés étrangères dans les logs de l'application

