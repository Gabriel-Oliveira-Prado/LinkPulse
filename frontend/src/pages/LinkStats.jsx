import React, { useCallback, useEffect, useState } from 'react';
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
import { ArrowLeft, MousePointer, Calendar, ExternalLink, RefreshCw, TrendingUp, TrendingDown, Minus, QrCode, Link2 } from 'lucide-react';
import { api } from '../lib/api.js';
import { Badge } from '../components/Badge.jsx';
import { Button } from '../components/Button.jsx';
import { Card } from '../components/Card.jsx';
import { PulseLoader } from '../components/PulseLoader.jsx';
import { QrCodeDialog } from '../components/QrCodeDialog.jsx';

const DEVICE_COLORS = {
  Desktop: 'var(--color-accent)',
  Mobile: '#5B7DA8',
  Tablet: '#B98A3E',
  Bot: 'var(--color-danger)',
  Desconhecido: 'var(--color-text-muted)'
};

export const LinkStats = ({ slug, onBack, visitante, retencaoAnalyticsDias }) => {
  const [stats, setStats] = useState(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState(null);
  const [periodDays, setPeriodDays] = useState(30);
  const [showQrCode, setShowQrCode] = useState(false);

  const buscarEstatisticas = useCallback(async (slugToFetch) => {
    try {
      setLoading(true);
      setError(null);
      const data = await api.obterEstatisticasLink(slugToFetch, periodDays);
      setStats(data);
    } catch (err) {
      setError(err.message || 'Erro ao carregar analíticas do link.');
    } finally {
      setLoading(false);
    }
  }, [periodDays]);

  useEffect(() => {
    if (slug) {
      buscarEstatisticas(slug);
    }
  }, [buscarEstatisticas, slug]);

  if (!slug) return null;

  const qrClicks = stats?.distribuicaoOrigensAcesso
    ?.find((item) => item.origem === 'qr')?.quantidade ?? 0;
  const directClicks = stats?.distribuicaoOrigensAcesso
    ?.find((item) => item.origem === 'direct')?.quantidade ?? 0;
  const periodLabel = stats?.todoHistoricoDisponivel
    ? 'Todo o histórico disponível'
    : `Últimos ${stats?.diasPeriodo ?? periodDays} dias`;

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
                const isExpired = stats.expiraEm && new Date(stats.expiraEm) <= new Date();
                return (
                  <Badge variant={isExpired ? 'expired' : stats.ativo ? 'active' : 'inactive'}>
                    {isExpired ? 'Expirado' : stats.ativo ? 'Ativo' : 'Inativo'}
                  </Badge>
                );
              })()}
            </div>
            {stats && (
              <p style={{ fontSize: '0.875rem', color: 'var(--color-text-secondary)', wordBreak: 'break-all', display: 'flex', alignItems: 'center', gap: 'var(--space-1)', marginTop: 'var(--space-1)', flexWrap: 'wrap' }}>
                <span>Destino:</span>
                <a
                  href={stats.urlOriginal}
                  target="_blank"
                  rel="noopener noreferrer"
                  style={{ color: 'var(--color-text-primary)', textDecoration: 'none', display: 'inline-flex', alignItems: 'center', gap: 'var(--space-1)', wordBreak: 'break-all' }}
                >
                  {stats.urlOriginal}
                  <ExternalLink size={14} />
                </a>
              </p>
            )}
          </div>
        </div>
        <div style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-2)', flexWrap: 'wrap' }}>
          {stats && (
            <Button variant="secondary" size="sm" onClick={() => setShowQrCode(true)} icon={<QrCode size={16} />}>
              Ver QR Code
            </Button>
          )}
          <select
            value={periodDays}
            onChange={(event) => setPeriodDays(Number(event.target.value))}
            aria-label="Período das estatísticas"
            className="period-select"
          >
            <option value={7}>7 dias</option>
            <option value={30}>30 dias</option>
            <option value={90}>90 dias</option>
            <option value={180}>180 dias</option>
            <option value={0}>Tudo disponível</option>
          </select>
          <Button variant="secondary" size="sm" onClick={() => buscarEstatisticas(slug)} icon={<RefreshCw size={16} />}>
            Atualizar
          </Button>
        </div>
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
                <span style={{ fontSize: '0.8rem', color: 'var(--color-text-secondary)', fontWeight: 600 }}>Total disponível</span>
                <div style={{ fontSize: '1.5rem', fontWeight: 800, color: 'var(--color-text-primary)' }}>{stats.totalCliques}</div>
              </div>
            </Card>

            <Card style={{ padding: 'var(--space-4)', display: 'flex', alignItems: 'center', gap: 'var(--space-3)' }}>
              <div style={{ width: '44px', height: '44px', borderRadius: 'var(--radius-main)', backgroundColor: 'var(--color-accent-glow)', color: 'var(--color-accent)', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
                <Calendar size={22} />
              </div>
              <div>
                <span style={{ fontSize: '0.8rem', color: 'var(--color-text-secondary)', fontWeight: 600 }}>Criado em</span>
                <div style={{ fontSize: '0.95rem', fontWeight: 700, color: 'var(--color-text-primary)', marginTop: 'var(--space-1)' }}>
                  {new Date(stats.criadoEm).toLocaleDateString('pt-BR')}
                </div>
              </div>
            </Card>

            <Card style={{ padding: 'var(--space-4)', display: 'flex', alignItems: 'center', gap: 'var(--space-3)' }}>
              <div style={{ width: '44px', height: '44px', borderRadius: 'var(--radius-main)', backgroundColor: 'var(--color-accent-glow)', color: 'var(--color-accent)', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
                {stats.percentualVariacao === null || stats.percentualVariacao === 0
                  ? <Minus size={22} />
                  : stats.percentualVariacao > 0
                    ? <TrendingUp size={22} />
                    : <TrendingDown size={22} />}
              </div>
              <div>
                <span style={{ fontSize: '0.8rem', color: 'var(--color-text-secondary)', fontWeight: 600 }}>{periodLabel}</span>
                <div style={{ fontSize: '1.1rem', fontWeight: 800, color: 'var(--color-text-primary)' }}>
                  {stats.cliquesPeriodo} cliques
                </div>
                <span style={{ fontSize: '0.75rem', color: 'var(--color-text-muted)' }}>
                  {stats.percentualVariacao === null
                    ? stats.todoHistoricoDisponivel ? 'Sem comparação de período' : 'Sem base no período anterior'
                    : `${stats.percentualVariacao > 0 ? '+' : ''}${stats.percentualVariacao}% vs. período anterior`}
                </span>
              </div>
            </Card>
          </div>

          <p className="analytics-retention-note">
            {visitante
              ? `Como visitante, seus analytics disponíveis são mantidos por até ${retencaoAnalyticsDias ?? 180} dias. Uma conta preserva o histórico enquanto existir.`
              : stats.todoHistoricoDisponivel
              ? `Exibindo todo o histórico desta conta desde ${new Date(stats.disponivelDesde).toLocaleDateString('pt-BR')}.`
              : 'Contas mantêm o histórico de análises sem expiração automática.'}
          </p>

          <Card title={`Desempenho de cliques — ${periodLabel.toLowerCase()}`}>
            <div style={{ height: '240px', width: '100%', marginTop: 'var(--space-3)' }}>
              <ResponsiveContainer width="100%" height="100%">
                <AreaChart data={stats.cliquesPorDia} margin={{ top: 10, right: 10, left: -20, bottom: 0 }}>
                  <defs>
                    <linearGradient id="pulseClickGradient" x1="0" y1="0" x2="0" y2="1">
                      <stop offset="5%" stopColor="var(--color-accent)" stopOpacity={0.4} />
                      <stop offset="95%" stopColor="var(--color-accent)" stopOpacity={0} />
                    </linearGradient>
                  </defs>
                  <XAxis
                    dataKey="data"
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
                  <Area type="monotone" dataKey="quantidade" stroke="var(--color-accent)" strokeWidth={2} fillOpacity={1} fill="url(#pulseClickGradient)" />
                </AreaChart>
              </ResponsiveContainer>
            </div>
          </Card>

          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(300px, 1fr))', gap: 'var(--space-6)' }}>
            <Card title="Top Origens de Tráfego">
              {stats.principaisReferenciadores.length === 0 ? (
                <p style={{ fontSize: '0.85rem', color: 'var(--color-text-secondary)' }}>Nenhum clique registrado ainda.</p>
              ) : (
                <div style={{ display: 'flex', flexDirection: 'column', gap: 'var(--space-3)', marginTop: 'var(--space-3)' }}>
                  {stats.principaisReferenciadores.map((ref, idx) => {
                    const percentage = stats.cliquesPeriodo > 0 ? Math.round((ref.quantidade / stats.cliquesPeriodo) * 100) : 0;
                    return (
                      <div key={idx} style={{ display: 'flex', flexDirection: 'column', gap: 'var(--space-1)' }}>
                        <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '0.85rem' }}>
                          <span style={{ fontWeight: 600, color: 'var(--color-text-primary)', textOverflow: 'ellipsis', overflow: 'hidden', whiteSpace: 'nowrap', maxWidth: '200px' }}>
                            {ref.referenciador}
                          </span>
                          <span style={{ color: 'var(--color-text-secondary)', fontWeight: 700 }}>
                            {ref.quantidade} ({percentage}%)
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
              {stats.distribuicaoDispositivos.length === 0 ? (
                <p style={{ fontSize: '0.85rem', color: 'var(--color-text-secondary)' }}>Nenhum clique registrado ainda.</p>
              ) : (
                <div className="device-breakdown-container">
                  <div style={{ width: '140px', height: '140px' }}>
                    <ResponsiveContainer width="100%" height="100%">
                      <PieChart>
                        <Pie
                          data={stats.distribuicaoDispositivos}
                          dataKey="quantidade"
                          nameKey="tipoDispositivo"
                          cx="50%"
                          cy="50%"
                          innerRadius={35}
                          outerRadius={60}
                          paddingAngle={3}
                        >
                          {stats.distribuicaoDispositivos.map((entry, index) => (
                            <Cell key={`cell-${index}`} fill={DEVICE_COLORS[entry.tipoDispositivo] || 'var(--color-text-muted)'} />
                          ))}
                        </Pie>
                      </PieChart>
                    </ResponsiveContainer>
                  </div>
                  <div style={{ display: 'flex', flexDirection: 'column', gap: 'var(--space-2)', flex: 1 }}>
                    {stats.distribuicaoDispositivos.map((dev, idx) => (
                      <div key={idx} style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', fontSize: '0.825rem' }}>
                        <div style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-2)' }}>
                          <span style={{ width: '10px', height: '10px', borderRadius: '50%', backgroundColor: DEVICE_COLORS[dev.tipoDispositivo] || 'var(--color-text-muted)' }} />
                          <span style={{ color: 'var(--color-text-primary)', fontWeight: 600 }}>{dev.tipoDispositivo}</span>
                        </div>
                        <span style={{ color: 'var(--color-text-secondary)', fontWeight: 700 }}>{dev.quantidade}</span>
                      </div>
                    ))}
                  </div>
                </div>
              )}
            </Card>
          </div>

          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(300px, 1fr))', gap: 'var(--space-6)' }}>
            <Card title="Canal de acesso">
              <div className="access-channel-grid">
                <div>
                  <span className="access-channel-grid__icon"><QrCode size={18} /></span>
                  <strong>{qrClicks.toLocaleString('pt-BR')}</strong>
                  <small>via QR Code</small>
                </div>
                <div>
                  <span className="access-channel-grid__icon"><Link2 size={18} /></span>
                  <strong>{directClicks.toLocaleString('pt-BR')}</strong>
                  <small>via link comum</small>
                </div>
              </div>
              <p className="analytics-card-note">
                A separação começa com os novos QR Codes rastreáveis; acessos antigos aparecem como link comum.
              </p>
            </Card>

            <Card title="Dispositivos via QR Code">
              {!stats.distribuicaoDispositivosQr?.length ? (
                <p style={{ fontSize: '0.85rem', color: 'var(--color-text-secondary)' }}>Nenhum acesso por QR neste período.</p>
              ) : (
                <div className="analytics-breakdown-list">
                  {stats.distribuicaoDispositivosQr.map((device) => {
                    const percentage = qrClicks > 0 ? Math.round((device.quantidade / qrClicks) * 100) : 0;
                    return (
                      <div key={device.tipoDispositivo}>
                        <span>{device.tipoDispositivo}</span>
                        <strong>{device.quantidade.toLocaleString('pt-BR')} ({percentage}%)</strong>
                      </div>
                    );
                  })}
                </div>
              )}
            </Card>
          </div>
        </>
      ) : null}
      {showQrCode && stats && (
        <QrCodeDialog
          link={{ codigo: stats.codigo, dominioPersonalizado: stats.dominioPersonalizado }}
          onClose={() => setShowQrCode(false)}
        />
      )}
    </div>
  );
};
