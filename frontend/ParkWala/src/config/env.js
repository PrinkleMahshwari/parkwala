const rawBase =
  import.meta.env.VITE_API_BASE_URL ||
  'https://parkwala-api-pk-f5hufjewb6ckdxeq.centralindia-01.azurewebsites.net';

export const ENV = {
  apiBaseUrl: rawBase.replace(/\/+$/, '').replace(/\/api$/i, ''),
  googleClientId: import.meta.env.VITE_GOOGLE_CLIENT_ID || '',
  officialEmail: import.meta.env.VITE_OFFICIAL_EMAIL || 'parkwala.official@gmail.com',
  linkedinUrl:
    import.meta.env.VITE_LINKEDIN_URL ||
    'https://www.linkedin.com/company/parkwala-official/',
  instagramUrl:
    import.meta.env.VITE_INSTAGRAM_URL ||
    'https://www.instagram.com/parkwala.official/',
  isProd: import.meta.env.PROD,
};