import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from "@angular/router";
import { filter, map, startWith } from 'rxjs';
import { AuthService } from "@/app/services/auth.service";
import { RoleTranslatorService } from "@/app/services/role-translator.service";
import { Role } from "@/app/models/current-user";

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive],
  templateUrl: './navbar.component.html',
  styleUrls: ['./navbar.component.css']
})
export class NavbarComponent {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly roleTranslator = inject(RoleTranslatorService);

  readonly $isLoggedIn = this.authService.$isLoggedIn;
  readonly $currentUser = this.authService.$currentUser;

  /** On the login page the form is the call to action, so the header button is hidden there. */
  readonly $isOnLoginPage = this.router.events.pipe(
    filter((event): event is NavigationEnd => event instanceof NavigationEnd),
    map((event) => event.urlAfterRedirects),
    startWith(this.router.url),
    map((url) => url.split(/[?#]/)[0] === '/login')
  );

  logout(): void {
    this.authService.logout().subscribe({
      next: () => this.router.navigate(['/'])
    });
  }

  getRoleTranslation(role: Role): string {
    return this.roleTranslator.translate(role);
  }

  get currentSchoolYear(): string {
    const now = new Date();
    const currentYear = now.getFullYear();
    const month = now.getMonth() + 1;

    const isNewSchoolYear = month >= 9;
    const startYear = isNewSchoolYear ? currentYear : currentYear - 1;

    return `${startYear}/${(startYear + 1).toString().slice(2)}`; // e.g., "2024/25"
  }

  protected readonly Role = Role;
}
