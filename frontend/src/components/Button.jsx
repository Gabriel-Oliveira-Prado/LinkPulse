import React from 'react';

export const Button = ({
  children,
  variant = 'primary',
  size = 'md',
  isLoading = false,
  icon,
  disabled,
  className = '',
  style,
  ...props
}) => {
  const getStyles = () => {
    let bg = 'var(--color-accent)';
    let color = 'var(--color-on-accent)';
    let border = 'none';

    if (variant === 'secondary') {
      bg = 'var(--color-surface)';
      color = 'var(--color-text-primary)';
      border = '1px solid var(--color-border)';
    } else if (variant === 'danger') {
      bg = 'var(--color-danger-bg)';
      color = 'var(--color-danger)';
      border = '1px solid var(--color-danger-border)';
    } else if (variant === 'ghost') {
      bg = 'transparent';
      color = 'var(--color-text-secondary)';
    } else if (variant === 'outline') {
      bg = 'transparent';
      color = 'var(--color-accent)';
      border = '1px solid var(--color-accent)';
    }

    const padding = size === 'sm' ? 'var(--space-2) var(--space-3)' : size === 'lg' ? 'var(--space-3) var(--space-6)' : 'var(--space-2) var(--space-4)';
    const fontSize = size === 'sm' ? '0.8rem' : size === 'lg' ? '1rem' : '0.875rem';

    return {
      display: 'inline-flex',
      alignItems: 'center',
      justifyContent: 'center',
      gap: 'var(--space-2)',
      fontWeight: 600,
      fontFamily: 'var(--font-sans)',
      borderRadius: 'var(--radius-main)',
      cursor: disabled || isLoading ? 'not-allowed' : 'pointer',
      opacity: disabled || isLoading ? 0.6 : 1,
      transition: 'all 0.2s ease',
      background: bg,
      color: color,
      border: border,
      padding: padding,
      fontSize: fontSize,
      outline: 'none',
      ...style
    };
  };

  return (
    <button
      style={getStyles()}
      disabled={disabled || isLoading}
      className={className}
      {...props}
    >
      {isLoading ? (
        <span style={{ display: 'inline-block', width: '14px', height: '14px', border: '2px solid currentColor', borderTopColor: 'transparent', borderRadius: '50%', animation: 'spin 0.8s linear infinite' }} />
      ) : icon ? (
        <span style={{ display: 'inline-flex', alignItems: 'center' }}>{icon}</span>
      ) : null}
      {children}
    </button>
  );
};