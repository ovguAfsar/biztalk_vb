import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';

import { RoleService } from '../../../core/services/role.service';

@Component({
  selector: 'app-role-selection-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './role-selection-page.component.html',
  styleUrl: './role-selection-page.component.css'
})
export class RoleSelectionPageComponent {
  private readonly roleService = inject(RoleService);
  private readonly router = inject(Router);

  protected username = '';
  protected password = '';
  protected errorMessage = '';
  protected isSubmitting = false;

  protected readonly demoAccounts = [
    {
      label: 'Admin',
      username: 'admin',
      password: 'admin123',
      description: 'Tam yetki'
    },
    {
      label: 'Kullanıcı',
      username: 'kullanici',
      password: 'kullanici123',
      description: 'Standart erişim'
    }
  ];

  protected login(): void {
    this.errorMessage = '';

    if (!this.username.trim() || !this.password) {
      this.errorMessage = 'Kullanıcı adı ve şifre girin.';
      return;
    }

    this.isSubmitting = true;
    this.roleService.login(this.username, this.password)
      .pipe(finalize(() => {
        this.isSubmitting = false;
      }))
      .subscribe({
        next: () => {
          void this.router.navigate(['/']);
        },
        error: (error: unknown) => {
          this.errorMessage = this.getLoginErrorMessage(error);
        }
      });
  }

  protected useDemoAccount(account: { username: string; password: string }): void {
    this.username = account.username;
    this.password = account.password;
    this.errorMessage = '';
  }

  private getLoginErrorMessage(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      return error.error?.title || 'Giriş yapılamadı.';
    }

    return 'Giriş yapılamadı.';
  }
}
