import { queryClient } from '../shared/queryClient';
import React from 'react';
import ReactDOM from 'react-dom/client';
import { QueryClientProvider } from '@tanstack/react-query';
import { RouterProvider } from 'react-router-dom';
import { router } from './router';
import { SiteSettingsApplier } from '../features/settings/useSiteSettings';
import { I18nSync } from '../i18n/I18nSync';
import '../index.css';


function App() {
  return (
    <React.StrictMode>
      <QueryClientProvider client={queryClient}>
        <SiteSettingsApplier />
        <I18nSync />
        <RouterProvider router={router} />
      </QueryClientProvider>
    </React.StrictMode>
  );
}

ReactDOM.createRoot(document.getElementById('root')!).render(<App />);
