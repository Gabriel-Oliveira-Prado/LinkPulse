import React from 'react';

export const Skeleton = ({
  height = '20px',
  width = '100%',
  borderRadius = 'var(--radius-main)'
}) => {
  return (
    <div
      style={{
        height,
        width,
        borderRadius,
        backgroundColor: 'var(--color-surface-hover)',
        backgroundImage: 'linear-gradient(90deg, transparent, rgba(255,255,255,0.7), transparent)',
        backgroundSize: '200% 100%',
        animation: 'shimmer-sweep 1.6s ease-in-out infinite'
      }}
    />
  );
};