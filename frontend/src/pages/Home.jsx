import React, { useEffect, useState } from 'react';
import { Link2, Copy, Check, ExternalLink, Globe, Calendar, Tag, ArrowRight, Clock, Folder, QrCode } from 'lucide-react';
import { api } from '../lib/api.js';
import { getShortUrl } from '../lib/linkUrls.js';
import { Button } from '../components/Button.jsx';
import { Input } from '../components/Input.jsx';
import { Card } from '../components/Card.jsx';
import { PulseLoader } from '../components/PulseLoader.jsx';
import { QrCodeDialog } from '../components/QrCodeDialog.jsx';
import { showToast } from '../lib/swal.js';

export const Home = ({ onLinkCreated, onViewDashboard }) => {
  const [originalUrl, setOriginalUrl] = useState('');
  const [customSlug, setCustomSlug] = useState('');
  const [expiresAt, setExpiresAt] = useState('');
  const [folder, setFolder] = useState('');
  const [tags, setTags] = useState('');
  const [customDomain, setCustomDomain] = useState('');
  const [showAdvanced, setShowAdvanced] = useState(false);

  const [loading, setLoading] = useState(false);
  const [error, setError] = useState(null);
  const [createdLink, setCreatedLink] = useState(null);
  const [copied, setCopied] = useState(false);
  const [showQrCode, setShowQrCode] = useState(false);

  const [recent, setRecent] = useState(null);
  const [recentLoading, setRecentLoading] = useState(true);

  const loadRecent = async () => {
    try {
      setRecentLoading(true);
      const res = await api.getLinks(1, 4);
      setRecent(res.items || []);
    } catch {
      setRecent([]);
    } finally {
      setRecentLoading(false);
    }
  };

  useEffect(() => {
    loadRecent();
  }, []);

  const handleSubmit = async (e) => {
    e.preventDefault();
    if (!originalUrl.trim()) return;

    try {
      setLoading(true);
      setError(null);
      setCreatedLink(null);

      const payload = {
        originalUrl: originalUrl.trim(),
        customSlug: customSlug.trim() || undefined,
        expiresAt: expiresAt ? new Date(expiresAt).toISOString() : undefined,
        folder: folder.trim() || undefined,
        tags: tags.split(',').map((tag) => tag.trim()).filter(Boolean),
        customDomain: customDomain.trim() || undefined
      };

      const result = await api.createLink(payload);
      setCreatedLink(result);
      setOriginalUrl('');
      setCustomSlug('');
      setExpiresAt('');
      setFolder('');
      setTags('');
      setCustomDomain('');
      setShowQrCode(false);
      setShowAdvanced(false);
      loadRecent();
      showToast({ title: 'Link encurtado com sucesso!', icon: 'success' });
      if (onLinkCreated) onLinkCreated(result);
    } catch (err) {
      setError(err.message || 'Ocorreu um erro ao encurtar o link.');
    } finally {
      setLoading(false);
    }
  };

  const copyToClipboard = async (url) => {
    try {
      await navigator.clipboard.writeText(url);
      setCopied(true);
      showToast({ title: 'Copiado para a área de transferência', icon: 'success' });
      setTimeout(() => setCopied(false), 2000);
    } catch {
      showToast({ title: 'Não foi possível copiar automaticamente', icon: 'error' });
    }
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: 'var(--space-8)', maxWidth: '760px', margin: '0 auto', width: '100%' }}>
      <div>
        <span
          style={{
            fontFamily: 'var(--font-mono)',
            fontSize: '0.78rem',
            color: 'var(--color-text-muted)',
            display: 'block',
            marginBottom: 'var(--space-2)'
          }}
        >
          → novo redirecionamento
        </span>

        <Card style={{ borderLeft: '3px solid var(--color-accent)' }}>
          <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: 'var(--space-4)' }}>
            <div style={{ display: 'flex', gap: 'var(--space-3)', flexWrap: 'wrap' }}>
              <div style={{ flex: '1 1 240px', minWidth: 0, width: '100%' }}>
                <Input
                  placeholder="Cole a URL completa aqui"
                  value={originalUrl}
                  onChange={(e) => setOriginalUrl(e.target.value)}
                  icon={<Globe size={18} />}
                  tabIndex={1}
                  required
                />
              </div>
              <Button
                type="submit"
                isLoading={loading}
                icon={<Link2 size={18} />}
                size="lg"
                tabIndex={2}
                className="btn-responsive-submit"
              >
                Encurtar
              </Button>
            </div>

            <div>
              <button
                type="button"
                onClick={() => setShowAdvanced(!showAdvanced)}
                style={{
                  background: 'transparent',
                  border: 'none',
                  color: 'var(--color-accent)',
                  fontSize: '0.85rem',
                  fontWeight: 600,
                  cursor: 'pointer',
                  padding: 0,
                  display: 'inline-flex',
                  alignItems: 'center',
                  gap: 'var(--space-1)'
                }}
              >
                {showAdvanced ? '− Ocultar opções' : '+ Personalizar slug, validade e organização'}
              </button>
            </div>

            {showAdvanced && (
              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(240px, 1fr))', gap: 'var(--space-4)', paddingTop: 'var(--space-3)', borderTop: '1px solid var(--color-border)' }}>
                <Input
                  label="Slug personalizado (opcional)"
                  placeholder="meu-slug"
                  value={customSlug}
                  onChange={(e) => setCustomSlug(e.target.value)}
                  icon={<Tag size={16} />}
                />
                <Input
                  label="Expira em (opcional)"
                  type="datetime-local"
                  value={expiresAt}
                  onChange={(e) => setExpiresAt(e.target.value)}
                  icon={<Calendar size={16} />}
                />
                <Input
                  label="Pasta (opcional)"
                  placeholder="Campanhas"
                  value={folder}
                  onChange={(e) => setFolder(e.target.value)}
                  icon={<Folder size={16} />}
                  maxLength={80}
                />
                <Input
                  label="Etiquetas (opcional)"
                  placeholder="social, lançamento"
                  value={tags}
                  onChange={(e) => setTags(e.target.value)}
                  icon={<Tag size={16} />}
                  hint="Separe por vírgulas. Até 8 etiquetas."
                />
                <Input
                  label="Domínio personalizado (opcional)"
                  placeholder="go.seudominio.com"
                  value={customDomain}
                  onChange={(e) => setCustomDomain(e.target.value)}
                  icon={<Globe size={16} />}
                  maxLength={253}
                  hint="Precisa estar autorizado no servidor e com DNS/TLS configurado."
                />
              </div>
            )}

            {error && (
              <div style={{ padding: 'var(--space-3)', borderRadius: 'var(--radius-main)', backgroundColor: 'var(--color-danger-bg)', border: '1px solid var(--color-danger-border)', color: 'var(--color-danger)', fontSize: '0.875rem' }}>
                {error}
              </div>
            )}
          </form>

          {createdLink && (
            <div style={{ marginTop: 'var(--space-6)', padding: 'var(--space-4)', borderRadius: 'var(--radius-main)', backgroundColor: 'var(--color-accent-glow)', border: '1px solid var(--color-accent-border)', display: 'flex', flexDirection: 'column', gap: 'var(--space-3)', animation: 'fade-up 0.25s ease' }}>
              <span style={{ fontSize: '0.78rem', fontWeight: 700, color: 'var(--color-accent)' }}>
                Pronto — seu link está ativo
              </span>
              <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 'var(--space-3)', flexWrap: 'wrap' }}>
                <a
                  href={getShortUrl(createdLink)}
                  target="_blank"
                  rel="noopener noreferrer"
                  style={{ fontSize: '1.1rem', fontWeight: 600, color: 'var(--color-text-primary)', fontFamily: 'var(--font-mono)', textDecoration: 'none', display: 'flex', alignItems: 'center', gap: 'var(--space-2)' }}
                >
                  {getShortUrl(createdLink)}
                  <ExternalLink size={16} style={{ color: 'var(--color-accent)' }} />
                </a>
                <div style={{ display: 'flex', gap: 'var(--space-2)' }}>
                  <Button
                    variant="primary"
                    size="sm"
                    onClick={() => copyToClipboard(getShortUrl(createdLink))}
                    icon={copied ? <Check size={16} /> : <Copy size={16} />}
                  >
                    {copied ? 'Copiado' : 'Copiar'}
                  </Button>
                  <Button
                    variant="secondary"
                    size="sm"
                    onClick={() => setShowQrCode((visible) => !visible)}
                    icon={<QrCode size={16} />}
                  >
                    QR Code
                  </Button>
                  {onViewDashboard && (
                    <Button variant="secondary" size="sm" onClick={onViewDashboard} icon={<ArrowRight size={16} />}>
                      Ver todos
                    </Button>
                  )}
                </div>
              </div>
              {showQrCode && (
                <QrCodeDialog link={createdLink} onClose={() => setShowQrCode(false)} />
              )}
            </div>
          )}
        </Card>
      </div>

      <div>
        <span
          style={{
            fontFamily: 'var(--font-mono)',
            fontSize: '0.78rem',
            color: 'var(--color-text-muted)',
            display: 'flex',
            alignItems: 'center',
            gap: 'var(--space-2)',
            marginBottom: 'var(--space-2)'
          }}
        >
          <Clock size={13} /> últimos criados
        </span>

        <Card style={{ padding: recentLoading || (recent && recent.length === 0) ? 'var(--space-4)' : 0 }}>
          {recentLoading ? (
            <PulseLoader height={40} />
          ) : recent && recent.length > 0 ? (
            <div>
              {recent.map((item, idx) => (
                <div
                  key={item.id}
                  style={{
                    display: 'flex',
                    alignItems: 'center',
                    justifyContent: 'space-between',
                    gap: 'var(--space-3)',
                    padding: 'var(--space-3) var(--space-4)',
                    borderBottom: idx < recent.length - 1 ? '1px solid var(--color-border)' : 'none'
                  }}
                >
                  <div style={{ minWidth: 0, display: 'flex', flexDirection: 'column', gap: '2px' }}>
                    <a
                      href={getShortUrl(item)}
                      target="_blank"
                      rel="noopener noreferrer"
                      style={{ fontFamily: 'var(--font-mono)', fontWeight: 600, color: 'var(--color-accent)', textDecoration: 'none', fontSize: '0.9rem' }}
                    >
                      {item.customDomain ? `${item.customDomain}/${item.slug}` : `/r/${item.slug}`}
                    </a>
                    <span style={{ fontSize: '0.8rem', color: 'var(--color-text-secondary)', whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }} title={item.originalUrl}>
                      {item.originalUrl}
                    </span>
                  </div>
                  <span style={{ fontSize: '0.8rem', color: 'var(--color-text-muted)', fontFamily: 'var(--font-mono)', flexShrink: 0 }}>
                    {item.totalClicks} clique{item.totalClicks === 1 ? '' : 's'}
                  </span>
                </div>
              ))}
            </div>
          ) : (
            <p style={{ fontSize: '0.875rem', color: 'var(--color-text-secondary)' }}>
              Nenhum link criado ainda — o primeiro que você encurtar aparece aqui.
            </p>
          )}
        </Card>
      </div>
    </div>
  );
};
