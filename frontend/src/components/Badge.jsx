import React from 'react';

export const Badge = ({ variant, children }) => {
  const getStyles = () => {
    let bg = 'var(--color-surface-hover)';
    let color = 'var(--color-text-secondary)';
    let border = '1px solid var(--color-border)';

    if (variant === 'active') {
      bg = 'var(--color-success-bg)';
      color = 'var(--color-success)';
      border = '1px solid var(--color-success-border)';
    } else if (variant === 'expired') {
      bg = '#FBF3E7';
      color = '#8A5A1F';
      border = '1px solid #EAD9BC';
    } else if (variant === 'inactive') {
      bg = 'var(--color-danger-bg)';
      color = 'var(--color-danger)';
      border = '1px solid var(--color-danger-border)';
    }

    return {
      display: 'inline-flex',
      alignItems: 'center',
      gap: 'var(--space-1)',
      fontSize: '0.78rem',
      fontWeight: 600,
      padding: 'var(--space-1) var(--space-3)',
      borderRadius: '9999px',
      background: bg,
      color: color,
      border: border
    };
  };

  return <span style={getStyles()}>{children}</span>;
};