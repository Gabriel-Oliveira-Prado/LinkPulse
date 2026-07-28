import React, { useEffect, useState } from 'react';
import {
  ResponsiveContainer,
  AreaChart,
  Area,
  XAxis,
  YAxis,
  Tooltip,
  PieChart,
  Pie,
  Cell
} from 'recharts';
import { ArrowLeft, MousePointer, Calendar, ExternalLink, RefreshCw } from 'lucide-react';
import { api } from '../lib/api.js';
import { Badge } from '../components/Badge.jsx';
import { Button } from '../components/Button.jsx';
import { Card } from '../components/Card.jsx';
import { PulseLoader } from '../components/PulseLoader.jsx';

const DEVICE_COLORS = {
  Desktop: 'var(--color-accent)',
  Mobile: '#5B7DA8',
  Tablet: '#B98A3E',
  Bot: 'var(--color-danger)',
  Desconhecido: 'var(--color-text-muted)'
};

export const LinkStats = ({ slug, onBack }) => {
  const [stats, setStats] = useState(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState(null);

  const fetchStats = async (slugToFetch) => {
    try {
      setLoading(true);
      setError(null);
      const data = await api.getLinkStats(slugToFetch);
      setStats(data);
    } catch (err) {
      setError(err.message || 'Erro ao carregar analíticas do link.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    if (slug) {
      fetchStats(slug);
    }
  }, [slug]);

  if (!slug) return null;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 'var(--space-6)', width: '100%' }}>
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 'var(--space-4)', flexWrap: 'wrap' }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-3)', flexWrap: 'wrap', flex: '1 1 auto', minWidth: 0 }}>
          <Button variant="ghost" size="sm" onClick={onBack} icon={<ArrowLeft size={18} />}>
            Voltar
          </Button>
          <div style={{ minWidth: 0, flex: '1 1 auto' }}>
            <div style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-2)', flexWrap: 'wrap' }}>
              <h2 style={{ fontSize: '1.5rem', fontWeight: 800, color: 'var(--color-accent)', fontFamily: 'var(--font-mono)', wordBreak: 'break-all' }}>
                /r/{slug}
              </h2>
              {stats && (() => {
                const isExpired = stats.expiresAt && new Date(stats.expiresAt) <= new Date();
                return (
                  <Badge variant={isExpired ? 'expired' : stats.isActive ? 'active' : 'inactive'}>
                    {isExpired ? 'Expirado' : stats.isActive ? 'Ativo' : 'Inativo'}
                  </Badge>
                );
              })()}
            </div>
            {stats && (
              <p style={{ fontSize: '0.875rem', color: 'var(--color-text-secondary)', wordBreak: 'break-all', display: 'flex', alignItems: 'center', gap: 'var(--space-1)', marginTop: 'var(--space-1)', flexWrap: 'wrap' }}>
                <span>Destino:</span>
                <a
                  href={stats.originalUrl}
                  target="_blank"
                  rel="noopener noreferrer"
                  style={{ color: 'var(--color-text-primary)', textDecoration: 'none', display: 'inline-flex', alignItems: 'center', gap: 'var(--space-1)', wordBreak: 'break-all' }}
                >
                  {stats.originalUrl}
                  <ExternalLink size={14} />
                </a>
              </p>
            )}
          </div>
        </div>
        <Button variant="secondary" size="sm" onClick={() => fetchStats(slug)} icon={<RefreshCw size={16} />}>
          Atualizar
        </Button>
      </div>

      {error && (
        <div style={{ padding: 'var(--space-4)', borderRadius: 'var(--radius-main)', backgroundColor: 'var(--color-danger-bg)', border: '1px solid var(--color-danger-border)', color: 'var(--color-danger)', fontSize: '0.9rem' }}>
          {error}
        </div>
      )}

      {loading && !stats ? (
        <Card>
          <PulseLoader label="Calculando analíticas..." />
        </Card>
      ) : stats ? (
        <>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))', gap: 'var(--space-4)' }}>
            <Card style={{ padding: 'var(--space-4)', display: 'flex', alignItems: 'center', gap: 'var(--space-3)' }}>
              <div style={{ width: '44px', height: '44px', borderRadius: 'var(--radius-main)', backgroundColor: 'var(--color-accent-glow)', color: 'var(--color-accent)', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
                <MousePointer size={22} />
              </div>
              <div>
                <span style={{ fontSize: '0.8rem', color: 'var(--color-text-secondary)', fontWeight: 600 }}>Total de Cliques</span>
                <div style={{ fontSize: '1.5rem', fontWeight: 800, color: 'var(--color-text-primary)' }}>{stats.totalClicks}</div>
              </div>
            </Card>

            <Card style={{ padding: 'var(--space-4)', display: 'flex', alignItems: 'center', gap: 'var(--space-3)' }}>
              <div style={{ width: '44px', height: '44px', borderRadius: 'var(--radius-main)', backgroundColor: 'var(--color-accent-glow)', color: 'var(--color-accent)', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
                <Calendar size={22} />
              </div>
              <div>
                <span style={{ fontSize: '0.8rem', color: 'var(--color-text-secondary)', fontWeight: 600 }}>Criado em</span>
                <div style={{ fontSize: '0.95rem', fontWeight: 700, color: 'var(--color-text-primary)', marginTop: 'var(--space-1)' }}>
                  {new Date(stats.createdAt).toLocaleDateString('pt-BR')}
                </div>
              </div>
            </Card>
          </div>

          <Card title="Desempenho de Cliques (Últimos 30 dias)">
            <div style={{ height: '240px', width: '100%', marginTop: 'var(--space-3)' }}>
              <ResponsiveContainer width="100%" height="100%">
                <AreaChart data={stats.clicksByDay} margin={{ top: 10, right: 10, left: -20, bottom: 0 }}>
                  <defs>
                    <linearGradient id="pulseClickGradient" x1="0" y1="0" x2="0" y2="1">
                      <stop offset="5%" stopColor="var(--color-accent)" stopOpacity={0.4} />
                      <stop offset="95%" stopColor="var(--color-accent)" stopOpacity={0} />
                    </linearGradient>
                  </defs>
                  <XAxis
                    dataKey="date"
                    tickFormatter={(val) => val.substring(8, 10) + '/' + val.substring(5, 7)}
                    stroke="var(--color-text-muted)"
                    fontSize={11}
                  />
                  <YAxis stroke="var(--color-text-muted)" fontSize={11} allowDecimals={false} />
                  <Tooltip
                    contentStyle={{ backgroundColor: 'var(--color-surface)', borderColor: 'var(--color-border)', borderRadius: 'var(--radius-main)', color: 'var(--color-text-primary)' }}
                    labelFormatter={(label) => `Data: ${label}`}
                    formatter={(val) => [`${val} clique(s)`, 'Cliques']}
                  />
                  <Area type="monotone" dataKey="count" stroke="var(--color-accent)" strokeWidth={2} fillOpacity={1} fill="url(#pulseClickGradient)" />
                </AreaChart>
              </ResponsiveContainer>
            </div>
          </Card>

          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(300px, 1fr))', gap: 'var(--space-6)' }}>
            <Card title="Top Origens de Tráfego">
              {stats.topReferrers.length === 0 ? (
                <p style={{ fontSize: '0.85rem', color: 'var(--color-text-secondary)' }}>Nenhum clique registrado ainda.</p>
              ) : (
                <div style={{ display: 'flex', flexDirection: 'column', gap: 'var(--space-3)', marginTop: 'var(--space-3)' }}>
                  {stats.topReferrers.map((ref, idx) => {
                    const percentage = stats.totalClicks > 0 ? Math.round((ref.count / stats.totalClicks) * 100) : 0;
                    return (
                      <div key={idx} style={{ display: 'flex', flexDirection: 'column', gap: 'var(--space-1)' }}>
                        <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '0.85rem' }}>
                          <span style={{ fontWeight: 600, color: 'var(--color-text-primary)', textOverflow: 'ellipsis', overflow: 'hidden', whiteSpace: 'nowrap', maxWidth: '200px' }}>
                            {ref.referrer}
                          </span>
                          <span style={{ color: 'var(--color-text-secondary)', fontWeight: 700 }}>
                            {ref.count} ({percentage}%)
                          </span>
                        </div>
                        <div style={{ width: '100%', height: '6px', backgroundColor: 'var(--color-border)', borderRadius: '3px', overflow: 'hidden' }}>
                          <div style={{ width: `${percentage}%`, height: '100%', backgroundColor: 'var(--color-accent)', borderRadius: '3px' }} />
                        </div>
                      </div>
                    );
                  })}
                </div>
              )}
            </Card>

            <Card title="Dispositivos">
              {stats.deviceBreakdown.length === 0 ? (
                <p style={{ fontSize: '0.85rem', color: 'var(--color-text-secondary)' }}>Nenhum clique registrado ainda.</p>
              ) : (
                <div className="device-breakdown-container">
                  <div style={{ width: '140px', height: '140px' }}>
                    <ResponsiveContainer width="100%" height="100%">
                      <PieChart>
                        <Pie
                          data={stats.deviceBreakdown}
                          dataKey="count"
                          nameKey="deviceType"
                          cx="50%"
                          cy="50%"
                          innerRadius={35}
                          outerRadius={60}
                          paddingAngle={3}
                        >
                          {stats.deviceBreakdown.map((entry, index) => (
                            <Cell key={`cell-${index}`} fill={DEVICE_COLORS[entry.deviceType] || 'var(--color-text-muted)'} />
                          ))}
                        </Pie>
                      </PieChart>
                    </ResponsiveContainer>
                  </div>
                  <div style={{ display: 'flex', flexDirection: 'column', gap: 'var(--space-2)', flex: 1 }}>
                    {stats.deviceBreakdown.map((dev, idx) => (
                      <div key={idx} style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', fontSize: '0.825rem' }}>
                        <div style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-2)' }}>
                          <span style={{ width: '10px', height: '10px', borderRadius: '50%', backgroundColor: DEVICE_COLORS[dev.deviceType] || 'var(--color-text-muted)' }} />
                          <span style={{ color: 'var(--color-text-primary)', fontWeight: 600 }}>{dev.deviceType}</span>
                        </div>
                        <span style={{ color: 'var(--color-text-secondary)', fontWeight: 700 }}>{dev.count}</span>
                      </div>
                    ))}
                  </div>
                </div>
              )}
            </Card>
          </div>
        </>
      ) : null}
    </div>
  );
};