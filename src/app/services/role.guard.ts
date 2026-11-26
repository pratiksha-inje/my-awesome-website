import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

export const roleGuard: CanActivateFn = (route, state) => {
  const auth = inject(AuthService);
  if (!auth.isAuthenticated()) return inject(Router).createUrlTree(['/auth'], { queryParams: { redirect: state.url } });
  const roles = route.data['roles'] as string[];
  return roles.some(role => auth.hasRole(role)) || inject(Router).createUrlTree(['/products']);
};
