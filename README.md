# VigorCRM – Monorepo (Backend .NET 8 + Frontend React Vite)

## 🧭 Overview

VigorCRM est une application CRM complète avec un backend .NET 8 (API REST + SignalR) et un frontend React (Vite, TypeScript, shadcn-ui, Tailwind). Ce README centralise toutes les informations pour installer, configurer, lancer, et contribuer au projet.

---

## 🗂️ Monorepo & Structure

- **work/**
  - `VigorCrm.sln`
  - `src/VigorCrm.Api/` – API ASP.NET Core (JWT, Swagger, SignalR)
  - `src/VigorCrm.Application/` – Services métier, validations (FluentValidation)
  - `src/VigorCrm.Domain/` – Entités et enums
  - `src/VigorCrm.Infrastructure/` – EF Core (PostgreSQL), DbContext, Migrations
- **vigor-crm-main/** – Frontend React Vite TypeScript (shadcn-ui, Tailwind)

---

## 🛠️ Stack Technique

- **Backend:** .NET 8, ASP.NET Core, EF Core (Npgsql), FluentValidation, Serilog, SignalR
- **Frontend:** React 18, Vite, TypeScript, React Router, TanStack Query, Tailwind, shadcn-ui, axios, Recharts
- **DB:** PostgreSQL 14+
- **Auth:** JWT (HS256) avec rôles (admin/user)

---

## ✅ Fonctionnalités

- **Auth & Rôles** – Login/Logout JWT, rôles, guards
- **Contacts** – CRUD, recherche/filtre, import/export CSV
- **Interactions** – Appels/emails/réunions/notifications, association contact/groupe
- **Opportunités (Deals)** – CRUD, pipeline (new → done/cancelled), association client, valeur totale
- **Pipeline visuel** – Vue Kanban drag & drop
- **Rappels (Reminders)** – CRUD, priorité, statut, association (interaction/user/groupe)
- **Réunions & Discussions** – Group chat, temps réel (SignalR), lecture, admin en couleur
- **Dashboard** – Stats globales (admin) / perso (user)
- **Rapports** – Répartition interactions et opportunités, export
- **Journal d’activité** – Filtre par type, recherche
- **Chatbot** – Interface + API backend simple
- **Utilisateurs** – CRUD, (dés)activation, rôles
- **Administration** – Vue d’ensemble, KPI, notifications, modération, reconnaissance
- **Profil** – Infos perso, job title, bio, préférences
- **Paramètres (Settings)** – Backend présent (`SettingsController`, service), clés et configuration système
- **Suppléments** – Produits, Commandes, Groupes, Objectifs, Notes, Feedbacks, Inventaire

---

## 🔌 Ports, URLs & Endpoints

- **API base URL (dev):** `http://localhost:5273`
  - Swagger: `http://localhost:5273/swagger`
  - SignalR hub: `http://localhost:5273/hubs/chat`
- **Frontend (Vite):** `http://localhost:5173`
- **CORS (dev):** Autorise `http://localhost:5173` et `http://localhost:8080`

Front utilise `VITE_API_URL` (fallback sur `http://localhost:5273`).

---

## 🔐 Configuration & Environnements

### Backend (work/src/VigorCrm.Api/appsettings*.json)

- Connexions PostgreSQL (deux alias équivalents) :
  - `ConnectionStrings:DefaultConnection`
  - `ConnectionStrings:PostgreSQL`
- JWT :
  - `Jwt:Key` (clé secrète)
  - `Jwt:Issuer` (par défaut "VigorCrm")
- CORS : `Cors:AllowedOrigins` (dev: 5173, 8080)

Extrait dev (à adapter pour votre machine):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=dzcrm;Username=<user>;Password=<pass>;Include Error Detail=true;Max Auto Prepare=0;"
  },
  "Jwt": {
    "Key": "<CHANGE_ME_SECURE_RANDOM>",
    "Issuer": "VigorCrm"
  },
  "Cors": { "AllowedOrigins": ["http://localhost:5173"] }
}
```

### Frontend (vigor-crm-main)

- Variables Vite (fichier `.env.local`) :
  - `VITE_API_URL=http://localhost:5273`

> Ne committez pas vos secrets. Utilisez des fichiers `.env.local` et variables d’environnement.

---

## 📦 Prérequis

- Node.js 18+ et npm
- .NET SDK 8.0+
- PostgreSQL 14+

Optionnel:
- `dotnet-ef` pour gérer les migrations en CLI: `dotnet tool install -g dotnet-ef`

---

## 🚀 Démarrage Rapide (Dev)

1) Base de données
- Créez une base PostgreSQL (ex: `dzcrm`) et un utilisateur.
- Mettez à jour la chaîne de connexion dans `appsettings.Development.json`.
- Appliquez les migrations EF Core:

```bash
# Depuis la racine du repo
dotnet tool update -g dotnet-ef

dotnet ef database update \
  --project work/src/VigorCrm.Infrastructure \
  --startup-project work/src/VigorCrm.Api
```

2) Backend API
```bash
# Lancer l’API (port 5273)
dotnet run --project work/src/VigorCrm.Api
# Swagger: http://localhost:5273/swagger
```

3) Frontend
```bash
cd vigor-crm-main
npm i
npm run dev
# http://localhost:5173
```

> L’API doit tourner avant le front. Vérifiez que `VITE_API_URL` pointe bien vers l’API.

---

## 🧱 Architecture Backend (résumé)

- `Program.cs`
  - Swagger en dev
  - CORS policy `Front`
  - AuthN/AuthZ via JWT
  - SignalR hub `/hubs/chat`
  - Services métier enregistrés (Auth, Users, Groups, Contacts, Deals, Reminders, Dashboard, Recognition, Settings, etc.)
- **EF Core**
  - DbContext dans `VigorCrm.Infrastructure`
  - Migrations dans `VigorCrm.Infrastructure/Migrations`
  - Initialisation/seed au démarrage désactivée par défaut (commentée)

---

## 🔎 Contrôleurs Principaux (API)

- Authentification: `AuthController`
- Contacts & CSV: `ContactsController`, `ContactsCsvController`
- Interactions & Messages: `InteractionsController`, `MessagesController`, `EmployeeInteractionsController`
- Deals/Pipeline: `DealsController`
- Rappels: `RemindersController`
- Dashboard & Reports: `DashboardController`, `AdminKpiController`
- Administration: `AdminDashboardController`, `AdminNotificationsController`, `AdminModerationController`, `RecognitionController`
- Utilisateurs & Profil: `UsersController`, `ProfileController`
- Paramètres: `SettingsController`
- Produits/Commandes/Inventaire: `ProductsController`, `OrdersController`, `InventoryController`
- Groupes, Notes, Objectifs, Feedbacks: `GroupsController`, `NotesController`, `ObjectivesController`, `FeedbacksController`
- Public/externes: `PublicOrdersController`, `PublicFeedbackController`, `PublicChatController`, `ChatbotController`, `SupportController`, `ChatController`

Explorez `work/src/VigorCrm.Api/Controllers/*` et Swagger pour le détail des endpoints.

---

## 🖥️ Frontend – Points clés

- Config API: `src/lib/api.ts` (axios, ajout automatique du Bearer token depuis `localStorage`)
- Routage & Pages: dashboard, contacts, interactions, pipeline, reminders, meetings, reports, activities, chatbot, users, admin, profile, settings
- UI: shadcn-ui + Tailwind, Recharts pour graphes, TanStack Query pour data fetching/cache

---

## 🧪 Qualité, Sécurité & Performance

- **Validation** – FluentValidation côté backend; à compléter côté frontend (React Hook Form + resolvers)
- **Erreurs** – Serilog activé, masquer détails en prod; messages standardisés recommandés
- **CORS** – Restreindre `AllowedOrigins` en prod
- **Rate limiting** – À ajouter si exposition publique
- **N+1 & Pagination** – Vérifier `Include`, activer pagination systématiquement
- **Cache** – Ajouter un cache pour données fréquemment lues si besoin

---

## 🔧 Commandes utiles

Backend
```bash
dotnet restore work/VigorCrm.sln
dotnet build work/VigorCrm.sln -c Release
dotnet run --project work/src/VigorCrm.Api
# Migrations
dotnet ef migrations add <Name> \
  --project work/src/VigorCrm.Infrastructure \
  --startup-project work/src/VigorCrm.Api
```

Frontend
```bash
npm -C vigor-crm-main i
npm -C vigor-crm-main run dev
npm -C vigor-crm-main run build
npm -C vigor-crm-main run preview
```

---

## 🐞 Dépannage

- **Swagger ne s’ouvre pas** – Vérifiez que l’environnement est `Development` (sinon activer Swagger en prod explicitement).
- **CORS** – Ajoutez l’URL du front dans `Cors:AllowedOrigins`.
- **401/403** – Vérifiez `Jwt:Key`/`Issuer` et le header `Authorization: Bearer <token>` côté front.
- **DB** – Assurez-vous que la chaîne de connexion PostgreSQL est valide et que les migrations sont appliquées.
- **SignalR** – Si cross-origin, `AllowCredentials()` + origins exacts requis.

---

## 🗺️ Roadmap suggérée (extraits)

- **Notifications temps réel** (in-app + navigateur)
- **Recherche globale** multi-modèles
- **Widgets Dashboard** personnalisables et comparaisons périodiques
- **Historique des modifications** (audit trail)
- **Exports avancés** (PDF/Excel) et rapports personnalisés

---

## 🤝 Contribution

- Branchez depuis `main`/`dev`, PR avec description claire
- Lint/format front (`npm run lint`) et build backend avant PR

---

## 📄 Licence

Projet interne. Droits réservés à l’équipe VigorCRM.
