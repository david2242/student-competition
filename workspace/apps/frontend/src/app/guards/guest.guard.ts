import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '@/app/services/auth.service';
import { catchError, map, of } from 'rxjs';

/**
 * Keeps signed-in users away from guest-only pages (the login page):
 * they are sent to the home page instead of seeing the login form again.
 */
export const guestGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (authService.$currentUser.value) {
    return router.createUrlTree(['/']);
  }

  // On a fresh page load the session is not known yet: ask the backend.
  return authService.info().pipe(
    map(() => router.createUrlTree(['/'])),
    catchError(() => of(true))
  );
};
