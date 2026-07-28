import React from 'react';

export const Card = ({
  children,
  title,
  subtitle,
  action,
  style,
  className = ''
}) => {
  return (
    <div
      style={{
        backgroundColor: 'var(--color-surface)',
        border: '1px solid var(--color-border)',
        borderRadius: 'var(--radius-main)',
        boxShadow: 'var(--shadow-card)',
        padding: 'var(--space-6)',
        ...style
      }}
      className={className}
    >
      {(title || action) && (
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', marginBottom: 'var(--space-4)' }}>
          <div>
            {title && <h3 style={{ fontSize: '1.1rem', fontWeight: 700, color: 'var(--color-text-primary)' }}>{title}</h3>}
            {subtitle && <p style={{ fontSize: '0.825rem', color: 'var(--color-text-secondary)', marginTop: 'var(--space-1)' }}>{subtitle}</p>}
          </div>
          {action && <div>{action}</div>}
        </div>
      )}
      {children}
    </div>
  );
};