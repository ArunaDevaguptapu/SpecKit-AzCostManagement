import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { AuthService } from '../../auth/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss'
})
export class LoginComponent implements OnInit {
  readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  ngOnInit(): void {
    this.auth.initialize();
  }

  async signIn(): Promise<void> {
    await this.auth.login();
  }

  selectSubscription(sub: any): void {
    this.auth.selectSubscription(sub);
    this.router.navigate(['/dashboard']);
  }
}
