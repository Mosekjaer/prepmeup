import { AdminClient, apiConfig } from '@prepmeup/api-client';

import { apiUrl } from './config';

export const apiBaseUrl = apiUrl;

export const adminClient = new AdminClient(apiBaseUrl, apiConfig);
