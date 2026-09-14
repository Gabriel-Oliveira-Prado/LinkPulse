import React from 'react';
import { BarChart2, LayoutDashboard, LogOut, PlusCircle, Settings, UserRound } from 'lucide-react';
import { Button } from './Button.jsx';
import { Logo } from './Logo.jsx';

const NavLink = ({ active, onClick, icon, children }) => (
  <button
    type="button"
    onClick={onClick}
    className={`header-nav__link ${active ? 'is-active' : ''}`}
  >
    {icon}
    {children}
  </button>
);

export const AppHeader = ({
  activeTab,
  selectedSlug,
  session,
  onNavigate,
  onOpenAccount,
  onOpenSettings,
  onLogout
}) => (
  <header className="site-header">
    <div className="header-container">
      <button
        type="button"
        className="header-brand"
        onClick={() => onNavigate('home')}
      >
        <Logo />
      </button>

      <nav className="header-nav">
        <NavLink
          active={activeTab === 'home'}
          onClick={() => onNavigate('home')}
          icon={<PlusCircle size={16} />}
        >
          Novo link
        </NavLink>

        <NavLink
          active={activeTab === 'dashboard'}
          onClick={() => onNavigate('dashboard')}
          icon={<LayoutDashboard size={16} />}
        >
          Meus links
        </NavLink>

        {selectedSlug && activeTab === 'stats' && (
          <NavLink active icon={<BarChart2 size={16} />}>
            /{selectedSlug}
          </NavLink>
        )}

        <div className="account-menu">
          {session.visitante ? (
            <Button
              variant="secondary"
              size="sm"
              icon={<UserRound size={15} />}
              onClick={onOpenAccount}
            >
              Entrar
            </Button>
          ) : (
            <>
              <Button
                variant="secondary"
                size="sm"
                icon={<Settings size={15} />}
                onClick={onOpenSettings}
                title={`Configurações de ${session.email}`}
              >
                <span className="account-menu__username">{session.email}</span>
              </Button>
              <Button
                variant="ghost"
                size="sm"
                icon={<LogOut size={15} />}
                onClick={onLogout}
                title="Sair da conta e continuar como visitante"
              >
                Sair
              </Button>
            </>
          )}
        </div>
      </nav>
    </div>
  </header>
);
