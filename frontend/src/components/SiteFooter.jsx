import React from 'react';

export const SiteFooter = ({ onNavigate }) => (
  <footer className="site-footer">
    <span>LinkPulse · Encurtador de Links</span>
    <nav aria-label="Informações legais">
      <a href="/legal/privacidade" onClick={(event) => { event.preventDefault(); onNavigate('legal-privacy'); }}>
        Privacidade
      </a>
      <a href="/legal/termos" onClick={(event) => { event.preventDefault(); onNavigate('legal-terms'); }}>
        Termos de Uso
      </a>
      <a href="/legal/cookies" onClick={(event) => { event.preventDefault(); onNavigate('legal-cookies'); }}>
        Cookies
      </a>
    </nav>
  </footer>
);
