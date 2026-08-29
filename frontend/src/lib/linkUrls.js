export const getShortUrl = (linkOrSlug) => {
  const slug = typeof linkOrSlug === 'string' ? linkOrSlug : linkOrSlug.slug;
  const domain = typeof linkOrSlug === 'string' ? null : linkOrSlug.customDomain;
  return domain ? `https://${domain}/${slug}` : `${window.location.origin}/r/${slug}`;
};

export const getQrCodeUrl = (linkOrSlug) => {
  const url = new URL(getShortUrl(linkOrSlug));
  url.searchParams.set('source', 'qr');
  return url.toString();
};
