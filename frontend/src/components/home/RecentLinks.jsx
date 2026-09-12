import React from 'react';
import { Clock } from 'lucide-react';
import { obterUrlCurta } from '../../lib/linkUrls.js';
import { Card } from '../Card.jsx';
import { PulseLoader } from '../PulseLoader.jsx';

export const RecentLinks = ({ items, loading }) => (
  <section>
    <span className="home-section-label home-section-label--icon">
      <Clock size={13} /> últimos criados
    </span>

    <Card
      className="recent-links-card"
      style={{ padding: loading || items.length === 0 ? 'var(--space-4)' : 0 }}
    >
      {loading ? (
        <PulseLoader height={40} />
      ) : items.length > 0 ? (
        <div>
          {items.map((item, index) => (
            <div
              className="recent-link"
              key={item.id}
              style={{ borderBottom: index < items.length - 1 ? '1px solid var(--color-border)' : 'none' }}
            >
              <div className="recent-link__details">
                <a href={obterUrlCurta(item)} target="_blank" rel="noopener noreferrer">
                  {item.dominioPersonalizado ? `${item.dominioPersonalizado}/${item.codigo}` : `/r/${item.codigo}`}
                </a>
                <span title={item.urlOriginal}>{item.urlOriginal}</span>
              </div>
              <span className="recent-link__clicks">
                {item.totalCliques} clique{item.totalCliques === 1 ? '' : 's'}
              </span>
            </div>
          ))}
        </div>
      ) : (
        <p className="recent-links-empty">
          Nenhum link criado ainda — o primeiro que você encurtar aparece aqui.
        </p>
      )}
    </Card>
  </section>
);
