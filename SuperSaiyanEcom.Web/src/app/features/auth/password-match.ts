import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

/** Group validator: `confirmKey` must equal `passwordKey`. Sets { passwordMismatch } on the group. */
export function passwordsMatch(passwordKey: string, confirmKey: string): ValidatorFn {
  return (group: AbstractControl): ValidationErrors | null => {
    const password = group.get(passwordKey)?.value;
    const confirm = group.get(confirmKey)?.value;
    return confirm && password !== confirm ? { passwordMismatch: true } : null;
  };
}

// Mirrors the API: BCrypt only reads 72 bytes, minimum 8 characters.
export const PASSWORD_MIN = 8;
export const PASSWORD_MAX = 72;
