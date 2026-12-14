import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatDividerModule } from '@angular/material/divider';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { MatMenuModule } from '@angular/material/menu';
import { MatSidenav, MatSidenavModule } from '@angular/material/sidenav';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth/auth.service';
import { injectIsCompactScreen } from '../core/ui/breakpoints';
import { ThemeService } from '../core/ui/theme.service';

interface NavigationLink {
  path: string;
  label: string;
  icon: string;
  adminOnly?: boolean;
}

const NAVIGATION: readonly NavigationLink[] = [
  { path: '/dashboard', label: 'Dashboard', icon: 'dashboard' },
  { path: '/tickets', label: 'Tickets', icon: 'confirmation_number' },
  { path: '/customers', label: 'Customers', icon: 'business' },
  { path: '/users', label: 'Users', icon: 'manage_accounts', adminOnly: true },
];

@Component({
  selector: 'app-shell',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    MatButtonModule,
    MatDividerModule,
    MatIconModule,
    MatListModule,
    MatMenuModule,
    MatSidenavModule,
    MatToolbarModule,
    MatTooltipModule,
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
  ],
  templateUrl: './shell.html',
  styleUrl: './shell.scss',
})
export class Shell {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly theme = inject(ThemeService);
  protected readonly user = this.auth.currentUser;
  protected readonly isHandset = injectIsCompactScreen();
  protected readonly links = computed(() =>
    NAVIGATION.filter((link) => !link.adminOnly || this.auth.isAdmin()),
  );
  protected readonly initials = computed(() =>
    (this.user()?.fullName ?? '')
      .split(' ')
      .map((part) => part.charAt(0))
      .slice(0, 2)
      .join('')
      .toUpperCase(),
  );

  protected closeOnHandset(drawer: MatSidenav): void {
    if (this.isHandset()) {
      void drawer.close();
    }
  }

  protected logout(): void {
    this.auth.logout();
    void this.router.navigate(['/login']);
  }
}
