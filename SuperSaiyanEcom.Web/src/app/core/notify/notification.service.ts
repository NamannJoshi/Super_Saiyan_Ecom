import { inject, Injectable } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly snackBar = inject(MatSnackBar);

  success(message: string): void {
    this.snackBar.open(message, 'OK', { duration: 3000 });
  }

  action(message: string, label: string, onAction: () => void, duration = 8000): void {
    this.snackBar.open(message, label, { duration }).onAction().subscribe(onAction);
  }

  error(message: string): void {
    this.snackBar.open(message, 'Dismiss', { duration: 6000 });
  }
}
