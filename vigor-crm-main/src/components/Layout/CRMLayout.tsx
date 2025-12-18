import React from 'react';
import { useAuth } from '@/contexts/AuthContext';
import { Button } from '@/components/ui/button';
import { Avatar, AvatarFallback } from '@/components/ui/avatar';
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger
} from '@/components/ui/dropdown-menu';
import {
  Sidebar,
  SidebarContent,
  SidebarGroup,
  SidebarGroupContent,
  SidebarGroupLabel,
  SidebarMenu,
  SidebarMenuItem,
  SidebarMenuButton,
  SidebarProvider,
  SidebarTrigger,
  useSidebar
} from '@/components/ui/sidebar';
import {
  Building2,
  Users,
  MessageSquare,
  MessageCircle,
  Target,
  Bot,
  BarChart3,
  Settings,
  LogOut,
  Menu,
  User,
  Bell,
  TrendingUp,
  GitBranch,
  Shield,
  Activity,
  Bell as BellIcon,
  LifeBuoy,
  MessageCircleQuestion
} from 'lucide-react';
import { NavLink, useLocation, useNavigate } from 'react-router-dom';
import { FeedbackDialog } from '@/components/feedback/FeedbackDialog';

const navigationItems = [
  { title: 'Dashboard', url: '/dashboard', icon: BarChart3, roles: ['admin', 'user', 'external'] },
  { title: 'Contacts', url: '/contacts', icon: Users, roles: ['admin', 'user', 'external'] },
  { title: 'Interactions', url: '/interactions', icon: MessageSquare, roles: ['admin', 'user', 'external'] },
  { title: 'Opportunités', url: '/opportunities', icon: Target, roles: ['admin', 'user', 'external'] },
  { title: 'Pipeline', url: '/pipeline', icon: GitBranch, roles: ['admin', 'user', 'external'] },
  { title: 'Rapports', url: '/reports', icon: TrendingUp, roles: ['admin', 'user', 'external'] },
  { title: 'Rappels', url: '/reminders', icon: Bell, roles: ['admin', 'user', 'external'] },
  { title: 'Activités', url: '/activities', icon: Activity, roles: ['admin'] },

  // Chatbot (Available for external and admin only)
  { title: 'Assistant', url: '/chatbot', icon: Bot, roles: ['external', 'admin'] },

  // Standard User Only (Support)
  { title: 'Donner de l\'aide', url: '/give-help', icon: LifeBuoy, roles: ['user', 'admin'] },

  // Admin Only
  { title: 'Avis Utilisateurs', url: '/admin/feedbacks', icon: MessageCircleQuestion, roles: ['admin'] },
  { title: 'Administration', url: '/admin', icon: Shield, roles: ['admin'] },
  { title: 'Utilisateurs', url: '/users', icon: User, roles: ['admin'] },
  { title: 'Paramètres', url: '/settings', icon: Settings, roles: ['admin'] },
];

const CRMSidebar = () => {
  const { user } = useAuth();
  const { state } = useSidebar();
  const location = useLocation();
  const collapsed = state === 'collapsed';

  const filteredItems = navigationItems.filter(item =>
    item.roles.includes(user?.role || 'user')
  );

  return (
    <Sidebar
      className={`${collapsed ? 'w-14' : 'w-64'} border-r bg-sidebar/95 text-sidebar-foreground backdrop-blur-sm`}
      collapsible="icon"
    >
      <SidebarContent>
        <div className="px-4 py-5 border-b border-sidebar-border/60 bg-gradient-to-r from-sidebar/90 via-sidebar to-background/40">
          <div className="flex items-center gap-3">
            <div className="w-9 h-9 bg-gradient-primary rounded-xl flex items-center justify-center shadow-sm">
              <Building2 className="w-5 h-5 text-primary-foreground" />
            </div>
            {!collapsed && (
              <div>
                <h2 className="font-semibold text-lg tracking-tight text-sidebar-foreground">Mini CRM</h2>
                <p className="text-[11px] text-sidebar-foreground/70 flex items-center gap-2">
                  <span className="inline-flex items-center rounded-full bg-sidebar-accent/40 px-2 py-0.5 text-[10px] uppercase tracking-wide">
                    {user?.role === 'admin' ? 'Admin' : (user?.role === 'external' ? 'Externe' : 'Utilisateur')}
                  </span>
                </p>
              </div>
            )}
          </div>
        </div>

        <SidebarGroup>
          <SidebarGroupLabel className="px-4 pt-4 pb-1 text-[11px] font-semibold uppercase tracking-[0.12em] text-sidebar-foreground/60">
            Navigation
          </SidebarGroupLabel>
          <SidebarGroupContent>
            <SidebarMenu className="px-2 pt-2 space-y-1.5">
              {filteredItems.map((item) => {
                const isActive = location.pathname === item.url;
                return (
                  <SidebarMenuItem key={item.title}>
                    <SidebarMenuButton
                      asChild
                      isActive={isActive}
                      className="group text-sidebar-foreground [&>svg]:text-sidebar-foreground [&>span]:text-sidebar-foreground"
                    >
                      <NavLink
                        to={item.url}
                        className={({ isActive }) =>
                          `relative flex items-center gap-3 px-3 py-2 rounded-full text-sm transition-all duration-200
                          ${isActive
                            ? 'bg-primary/90 text-primary-foreground shadow-md ring-1 ring-primary/40 scale-[1.02] [&>svg]:text-primary-foreground [&>span]:text-primary-foreground'
                            : 'text-sidebar-foreground hover:bg-sidebar-accent/70 hover:text-sidebar-accent-foreground hover:translate-x-0.5 [&>svg]:text-sidebar-foreground [&>span]:text-sidebar-foreground'}
                          `
                        }
                      >
                        <span className="relative flex items-center gap-3">
                          <span className="absolute -left-2 h-8 w-0.5 rounded-full bg-primary/0 group-hover:bg-primary/40 transition-colors duration-200" />
                          <item.icon className="w-5 h-5 flex-shrink-0" />
                          {!collapsed && <span className="font-medium tracking-tight">{item.title}</span>}
                        </span>
                      </NavLink>
                    </SidebarMenuButton>
                  </SidebarMenuItem>
                );
              })}
            </SidebarMenu>
          </SidebarGroupContent>
        </SidebarGroup>
      </SidebarContent>
    </Sidebar>
  );
};

const CRMHeader = () => {
  const { user, signOut } = useAuth();
  const navigate = useNavigate();

  return (
    <header className="h-16 border-b border-border/60 bg-card/80 backdrop-blur-md flex items-center justify-between px-6 shadow-sm">
      <div className="flex items-center gap-4">
        <SidebarTrigger />
        <div>
          <p className="text-sm text-muted-foreground">
            Bienvenue, <span className="font-medium text-foreground/90">{user?.name}</span>
          </p>
        </div>
      </div>

      <div className="flex items-center gap-3">
        {/* Only external users can give feedback */}
        {user?.role === 'external' && <FeedbackDialog />}

        <Button
          variant="outline"
          size="icon"
          className="hidden md:inline-flex rounded-full border-border/60 hover:border-primary/60 hover:bg-primary/5"
        >
          <BellIcon className="w-4 h-4" />
        </Button>

        <DropdownMenu>
          <DropdownMenuTrigger asChild>
            <Button variant="ghost" className="flex items-center gap-2 px-3 rounded-full border border-border/60 hover:border-primary/50">
              <Avatar className="w-8 h-8 ring-2 ring-primary/20">
                <AvatarFallback className="bg-gradient-primary text-primary-foreground text-sm">
                  {user?.name.split(' ').map(n => n[0]).join('')}
                </AvatarFallback>
              </Avatar>
              <span className="hidden md:block">{user?.name}</span>
            </Button>
          </DropdownMenuTrigger>
          <DropdownMenuContent align="end" className="w-56">
            <DropdownMenuLabel>Mon compte</DropdownMenuLabel>
            <DropdownMenuSeparator />
            <DropdownMenuItem onClick={() => navigate('/profile')}>
              <User className="w-4 h-4 mr-2" />
              Profil
            </DropdownMenuItem>
            {user?.role === 'admin' && (
              <DropdownMenuItem onClick={() => navigate('/settings')}>
                <Settings className="w-4 h-4 mr-2" />
                Paramètres
              </DropdownMenuItem>
            )}
            <DropdownMenuSeparator />
            <DropdownMenuItem onClick={() => { signOut(); navigate('/'); }} className="text-destructive">
              <LogOut className="w-4 h-4 mr-2" />
              Déconnexion
            </DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenu>
      </div>
    </header>
  );
};

interface CRMLayoutProps {
  children: React.ReactNode;
}

const CRMLayout: React.FC<CRMLayoutProps> = ({ children }) => {
  return (
    <SidebarProvider>
      <div className="min-h-screen bg-background flex w-full">
        <CRMSidebar />
        <div className="flex-1 flex flex-col">
          <CRMHeader />
          <main className="flex-1 p-6 overflow-auto">
            {children}
          </main>
        </div>
      </div>
    </SidebarProvider>
  );
};

export default CRMLayout;