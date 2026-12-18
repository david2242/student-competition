import { TestBed } from '@angular/core/testing';
import { Router, UrlTree, provideRouter } from '@angular/router';
import { BehaviorSubject, Observable, of, throwError } from 'rxjs';
import { guestGuard } from './guest.guard';
import { AuthService } from '@/app/services/auth.service';
import { CurrentUser } from '@/app/models/current-user';

describe('guestGuard', () => {
  let currentUser$: BehaviorSubject<CurrentUser | null>;
  let info: jest.Mock;

  const runGuard = () =>
    TestBed.runInInjectionContext(() => guestGuard({} as never, {} as never));

  const resolve = (result: ReturnType<typeof runGuard>): Promise<boolean | UrlTree> =>
    result instanceof Observable
      ? new Promise((done) => result.subscribe((value) => done(value as boolean | UrlTree)))
      : Promise.resolve(result as boolean | UrlTree);

  beforeEach(() => {
    currentUser$ = new BehaviorSubject<CurrentUser | null>(null);
    info = jest.fn();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: { $currentUser: currentUser$, info } },
      ],
    });
  });

  it('sends an already known signed-in user to the home page', async () => {
    currentUser$.next({ email: 'tanar@iskola.hu' } as CurrentUser);

    const result = await resolve(runGuard());

    expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toBe('/');
    expect(info).not.toHaveBeenCalled();
  });

  it('sends the user home when the backend confirms an existing session', async () => {
    info.mockReturnValue(of({ email: 'tanar@iskola.hu' }));

    const result = await resolve(runGuard());

    expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toBe('/');
  });

  it('shows the login page when there is no session', async () => {
    info.mockReturnValue(throwError(() => new Error('401')));

    expect(await resolve(runGuard())).toBe(true);
  });
});
