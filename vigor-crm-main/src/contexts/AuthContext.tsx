import React, { createContext, useContext, useEffect, useState } from 'react';
import { useToast } from '@/hooks/use-toast';
import api from '@/lib/api';

export type UserRole = 'admin' | 'user' | 'external';

export interface AuthUser {
  id: string;
  email: string;
  name: string;
  role: UserRole;
}

interface AuthContextType {
  user: AuthUser | null;
  signUp: (email: string, password: string, firstName: string, lastName: string) => Promise<{ error: any }>;
  signIn: (email: string, password: string) => Promise<{ error: any }>;
  signOut: () => Promise<void>;
  isLoading: boolean;
}

const AuthContext = createContext<AuthContextType | undefined>(undefined);

export const useAuth = (): AuthContextType => {
  const context = useContext(AuthContext);
  if (context === undefined) {
    throw new Error('useAuth must be used within an AuthProvider');
  }
  return context;
};

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [user, setUser] = useState<AuthUser | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const { toast } = useToast();

  useEffect(() => {
    // Vérifier si un utilisateur est déjà connecté
    const storedUser = localStorage.getItem('crm_user');
    if (storedUser) {
      try {
        setUser(JSON.parse(storedUser));
      } catch (e) {
        localStorage.removeItem('crm_user');
      }
    }
    setIsLoading(false);
  }, []);

  const signUp = async (email: string, password: string, firstName: string, lastName: string) => {
    try {
      setIsLoading(true);

      const res = await api.post('/api/auth/signup', {
        email,
        password,
        firstName,
        lastName
      });

      const { token, user: backendUser } = res.data as {
        token: string;
        user: { id: string; email: string; firstName?: string; lastName?: string; roles?: string[] };
      };

      const authUser: AuthUser = {
        id: backendUser.id,
        email: backendUser.email,
        name: `${backendUser.firstName ?? ''} ${backendUser.lastName ?? ''}`.trim() || backendUser.email,
        role: (backendUser.roles?.includes('admin') ? 'admin' : (backendUser.roles?.includes('external') ? 'external' : 'user')) as UserRole
      };

      localStorage.setItem('token', token);
      localStorage.setItem('crm_user', JSON.stringify(authUser));
      setUser(authUser);

      toast({
        title: "Inscription réussie",
        description: "Bienvenue dans votre CRM !",
      });

      return { error: null };
    } catch (error: any) {
      const message = error?.response?.data?.message || error?.message || "Une erreur est survenue lors de l'inscription";
      toast({
        title: "Erreur d'inscription",
        description: message,
        variant: "destructive",
      });
      return { error };
    } finally {
      setIsLoading(false);
    }
  };

  const signIn = async (email: string, password: string) => {
    try {
      setIsLoading(true);

      const res = await api.post('/api/auth/signin', { email, password });

      const { token, user: backendUser } = res.data as {
        token: string;
        user: { id: string; email: string; firstName?: string; lastName?: string; roles?: string[] };
      };

      const authUser: AuthUser = {
        id: backendUser.id,
        email: backendUser.email,
        name: `${backendUser.firstName ?? ''} ${backendUser.lastName ?? ''}`.trim() || backendUser.email,
        role: (backendUser.roles?.includes('admin') ? 'admin' : (backendUser.roles?.includes('external') ? 'external' : 'user')) as UserRole
      };

      localStorage.setItem('token', token);
      localStorage.setItem('crm_user', JSON.stringify(authUser));
      setUser(authUser);

      toast({
        title: "Connexion réussie",
        description: "Bienvenue dans votre CRM !",
      });

      return { error: null };
    } catch (error: any) {
      const message = error?.response?.data?.message || error?.message || "Une erreur est survenue lors de la connexion";
      toast({
        title: "Erreur de connexion",
        description: message,
        variant: "destructive",
      });
      return { error };
    } finally {
      setIsLoading(false);
    }
  };

  const signOut = async () => {
    try {
      setIsLoading(true);
      setUser(null);
      localStorage.removeItem('crm_user');
      localStorage.removeItem('token');

      toast({
        title: "Déconnexion",
        description: "À bientôt !",
      });
    } catch (error) {
      console.error('SignOut error:', error);
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <AuthContext.Provider value={{
      user,
      signUp,
      signIn,
      signOut,
      isLoading
    }}>
      {children}
    </AuthContext.Provider>
  );
};