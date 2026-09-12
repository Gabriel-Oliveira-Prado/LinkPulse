export const obterUrlCurta = (linkOrSlug) => {
  const codigo = typeof linkOrSlug === 'string' ? linkOrSlug : linkOrSlug.codigo;
  const dominio = typeof linkOrSlug === 'string' ? null : linkOrSlug.dominioPersonalizado;
  return dominio ? `https://${dominio}/${codigo}` : `${window.location.origin}/r/${codigo}`;
};

export const obterUrlQr = (linkOrSlug) => {
  const url = new URL(obterUrlCurta(linkOrSlug));
  url.searchParams.set('source', 'qr');
  return url.toString();
};
