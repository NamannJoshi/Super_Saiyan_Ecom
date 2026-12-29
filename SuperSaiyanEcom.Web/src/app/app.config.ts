import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  DEFAULT_CURRENCY_CODE,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter, withComponentInputBinding, withInMemoryScrolling } from '@angular/router';
import { routes } from './app.routes';
import { AuthService } from './core/auth/auth.service';
import { apiInterceptor } from './core/http/api.interceptor';
import { errorInterceptor } from './core/http/error.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(
      routes,
      withComponentInputBinding(),
      withInMemoryScrolling({ scrollPositionRestoration: 'enabled', anchorScrolling: 'enabled' }),
    ),
    // apiInterceptor first, so the error interceptor's replay of a request carries the same headers.
    provideHttpClient(withFetch(), withInterceptors([apiInterceptor, errorInterceptor])),
    // Find out who is signed in before the first route is matched, so guards never guess.
    provideAppInitializer(() => inject(AuthService).restoreSession()),
    // The API's prices are in INR (Stripe:Currency).
    { provide: DEFAULT_CURRENCY_CODE, useValue: 'INR' },
  ],
};
