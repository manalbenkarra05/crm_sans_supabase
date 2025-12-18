import { Toaster } from "@/components/ui/toaster";
import { Toaster as Sonner } from "@/components/ui/sonner";
import { TooltipProvider } from "@/components/ui/tooltip";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { BrowserRouter, Routes, Route } from "react-router-dom";
import { AuthProvider, useAuth } from "@/contexts/AuthContext";
import Login from "./pages/Login";
import Dashboard from "./pages/Dashboard";
import Contacts from "./pages/Contacts";
import Interactions from "./pages/Interactions";

import Opportunities from "./pages/Opportunities";
import Chatbot from "./pages/Chatbot";
import Pipeline from "./pages/Pipeline";
import Reports from "./pages/Reports";
import Users from "./pages/Users";
import Settings from "./pages/Settings";
import Profile from "./pages/Profile";
import Reminders from "./pages/Reminders";
import Admin from "./pages/Admin";
import Activities from "./pages/Activities";
import GiveHelp from "./pages/GiveHelp";
import AdminFeedbacks from "./pages/AdminFeedbacks";
import CRMLayout from "./components/Layout/CRMLayout";
import NotFound from "./pages/NotFound";

const queryClient = new QueryClient();

const AppRoutes = () => {
  const { user, isLoading } = useAuth();

  if (isLoading) {
    return (
      <div className="min-h-screen flex items-center justify-center bg-background">
        <div className="text-center">
          <div className="w-12 h-12 bg-gradient-primary rounded-xl mx-auto mb-4 animate-pulse"></div>
          <p className="text-muted-foreground">Chargement...</p>
        </div>
      </div>
    );
  }

  if (!user) {
    return <Login />;
  }

  return (
    <CRMLayout>
      <Routes>
        <Route path="/" element={<Dashboard />} />
        <Route path="/dashboard" element={<Dashboard />} />
        <Route path="/profile" element={<Profile />} />
        <Route path="/contacts" element={<Contacts />} />
        <Route path="/interactions" element={<Interactions />} />
        <Route path="/opportunities" element={<Opportunities />} />
        <Route path="/pipeline" element={<Pipeline />} />
        <Route path="/reports" element={<Reports />} />
        <Route path="/reminders" element={<Reminders />} />
        <Route path="/chatbot" element={<Chatbot />} />
        <Route path="/admin" element={<Admin />} />
        <Route path="/activities" element={<Activities />} />
        {user.role === 'admin' && (
          <>
            <Route path="/users" element={<Users />} />
            <Route path="/settings" element={<Settings />} />
            <Route path="/admin/feedbacks" element={<AdminFeedbacks />} />
          </>
        )}
        {(user.role === 'user' || user.role === 'admin') && (
          <Route path="/give-help" element={<GiveHelp />} />
        )}
        <Route path="*" element={<NotFound />} />
      </Routes>
    </CRMLayout>
  );
};

const App = () => (
  <QueryClientProvider client={queryClient}>
    <TooltipProvider>
      <Toaster />
      <Sonner />
      <BrowserRouter>
        <AuthProvider>
          <AppRoutes />
        </AuthProvider>
      </BrowserRouter>
    </TooltipProvider>
  </QueryClientProvider>
);

export default App;
