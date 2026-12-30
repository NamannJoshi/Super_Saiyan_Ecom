import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { CategoriesApi } from '../../core/api/categories.api';
import { ALLOWED_IMAGE_TYPES, imageLoads, isTrustedImageUrl, MAX_IMAGES, validateImageFile } from '../../core/api/image-rules';
import { ProductsApi } from '../../core/api/products.api';
import { UploadsApi } from '../../core/api/uploads.api';
import { ProductCategoryReadDto, ProductWriteDto, UploadSignatureDto } from '../../core/models/dtos';
import { NotificationService } from '../../core/notify/notification.service';
import { ProductImage } from '../../shared/product-image';
import { EmptyState, Spinner } from '../../shared/states';

/** Create (/admin/products/new) or edit (/admin/products/:id/edit). Limits mirror ProductWriteDto. */
@Component({
  selector: 'app-admin-product-form-page',
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
    MatSelectModule,
    MatSlideToggleModule,
    RouterLink,
    ProductImage,
    EmptyState,
    Spinner,
  ],
  template: `
    <div class="mx-auto max-w-3xl">
      <h2 class="mb-4 text-xl font-semibold">{{ id() ? 'Edit product' : 'New product' }}</h2>

      @if (notFound()) {
        <app-empty-state icon="search_off" title="Product not found">
          <a mat-stroked-button routerLink="../..">Back to products</a>
        </app-empty-state>
      } @else if (loading()) {
        <app-spinner />
      } @else {
        <form [formGroup]="form" (ngSubmit)="save()" class="flex flex-col gap-1">
          <mat-form-field>
            <mat-label>Title</mat-label>
            <input matInput formControlName="title" maxlength="256" />
            <mat-error>Required (max 256 characters).</mat-error>
          </mat-form-field>

          <mat-form-field>
            <mat-label>Description</mat-label>
            <textarea matInput rows="5" formControlName="description" maxlength="1256"></textarea>
            <mat-hint align="end">{{ form.controls.description.value.length }} / 1256</mat-hint>
          </mat-form-field>

          <div class="grid gap-x-4 sm:grid-cols-3">
            <mat-form-field>
              <mat-label>Price (₹)</mat-label>
              <input matInput type="number" min="0" step="0.01" formControlName="price" />
              <mat-error>Zero or more.</mat-error>
            </mat-form-field>
            <mat-form-field>
              <mat-label>Stock</mat-label>
              <input matInput type="number" min="0" step="1" formControlName="quantityInStock" />
              <mat-error>A whole number, zero or more.</mat-error>
            </mat-form-field>
            <mat-form-field>
              <mat-label>Category</mat-label>
              <mat-select formControlName="categoryId">
                @for (c of categories(); track c.id) {
                  <mat-option [value]="c.id">{{ c.name }}{{ c.isActive ? '' : ' (inactive)' }}</mat-option>
                }
              </mat-select>
              <mat-error>Choose a category.</mat-error>
              @if (!categories().length) {
                <mat-hint>Create a category first.</mat-hint>
              }
            </mat-form-field>
          </div>

          <div class="mb-3">
            <div class="mb-1 flex flex-wrap items-center gap-3">
              <button mat-stroked-button type="button" (click)="picker.click()" [disabled]="images().length >= maxImages">
                Add images
              </button>
              <input #picker type="file" multiple hidden [accept]="accept" (change)="onPick($event)" />
              <span class="text-sm opacity-70">
                JPG, PNG or WebP, up to 5 MB each ({{ images().length }} / {{ maxImages }}). The first is the main picture.
              </span>
            </div>

            @if (images().length) {
              <div class="mt-2 grid grid-cols-3 gap-3 sm:grid-cols-6">
                @for (img of images(); track img.key; let i = $index) {
                  <div class="flex flex-col gap-1">
                    <div class="relative">
                      <app-product-image [src]="img.preview" class="aspect-square w-full rounded-lg" />
                      @if (i === 0) {
                        <span class="absolute left-1 top-1 rounded bg-black/70 px-1 text-xs text-white">Main</span>
                      }
                    </div>
                    @if (img.status === 'uploading') {
                      <mat-progress-bar mode="determinate" [value]="img.percent" />
                    } @else if (img.status === 'error') {
                      <span class="text-xs text-red-700">{{ img.error }}</span>
                      @if (img.file) {
                        <button mat-button type="button" (click)="retry(img.key)">Retry</button>
                      }
                    }
                    <div class="flex flex-wrap">
                      @if (i > 0 && img.status === 'done') {
                        <button mat-button type="button" (click)="makeMain(img.key)">Make main</button>
                      }
                      <button mat-button type="button" (click)="remove(img.key)">Remove</button>
                    </div>
                  </div>
                }
              </div>
            }
          </div>

          <mat-slide-toggle formControlName="isActive" class="my-3">Active (visible in the shop)</mat-slide-toggle>

          <div class="flex gap-2">
            <button mat-flat-button type="submit" [disabled]="saving() || !imagesReady()">
              {{ id() ? 'Save changes' : 'Create product' }}
            </button>
            <a mat-button [routerLink]="id() ? '../..' : '..'">Cancel</a>
          </div>
        </form>
      }
    </div>
  `,
})
export class AdminProductFormPage {
  private readonly products = inject(ProductsApi);
  private readonly categoriesApi = inject(CategoriesApi);
  private readonly uploads = inject(UploadsApi);
  private readonly notify = inject(NotificationService);
  private readonly router = inject(Router);

  /** Route param :id; absent on /new. */
  readonly id = input<string>();

  protected readonly categories = signal<ProductCategoryReadDto[]>([]);
  protected readonly loading = signal(false);
  protected readonly notFound = signal(false);
  protected readonly saving = signal(false);

  protected readonly images = signal<ImageItem[]>([]);
  protected readonly maxImages = MAX_IMAGES;
  protected readonly accept = ALLOWED_IMAGE_TYPES.join(',');
  /** Saving is allowed only when nothing is uploading and nothing has failed. */
  protected readonly imagesReady = computed(() => this.images().every((i) => i.status === 'done'));
  private nextKey = 1;

  protected readonly form = inject(FormBuilder).nonNullable.group({
    title: ['', [Validators.required, Validators.maxLength(256)]],
    description: ['', Validators.maxLength(1256)],
    price: [0, [Validators.required, Validators.min(0)]],
    quantityInStock: [0, [Validators.required, Validators.min(0), Validators.pattern(/^\d+$/)]],
    categoryId: ['', Validators.required],
    isActive: [true],
  });

  constructor() {
    this.categoriesApi.list().subscribe((list) => this.categories.set(list));

    effect(() => {
      const id = this.id();
      if (id) untracked(() => this.load(id));
    });
  }

  protected async onPick(event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const files = Array.from(input.files ?? []);
    input.value = ''; // picking the same file again must fire a change
    if (!files.length) return;

    const room = this.maxImages - this.images().length;
    const accepted: File[] = [];
    for (const file of files) {
      const problem = validateImageFile(file);
      if (problem) this.notify.error(problem);
      else if (accepted.length >= room) this.notify.error(`At most ${this.maxImages} images per product.`);
      else accepted.push(file);
    }
    if (!accepted.length) return;

    const added: ImageItem[] = accepted.map((file) => ({
      key: this.nextKey++,
      preview: URL.createObjectURL(file),
      url: null,
      status: 'uploading',
      percent: 0,
      error: null,
      file,
    }));
    this.images.update((list) => [...list, ...added]);

    await this.uploadAll(added);
  }

  protected retry(key: number): void {
    const item = this.images().find((i) => i.key === key);
    if (!item?.file) return;
    this.patch(key, { status: 'uploading', percent: 0, error: null });
    void this.uploadAll([item]);
  }

  protected remove(key: number): void {
    const item = this.images().find((i) => i.key === key);
    if (item?.file) URL.revokeObjectURL(item.preview);
    this.images.update((list) => list.filter((i) => i.key !== key));
  }

  protected makeMain(key: number): void {
    this.images.update((list) => {
      const item = list.find((i) => i.key === key);
      return item ? [item, ...list.filter((i) => i.key !== key)] : list;
    });
  }

  protected save(): void {
    if (this.form.invalid || !this.imagesReady()) {
      this.form.markAllAsTouched();
      return;
    }

    const raw = this.form.getRawValue();
    const payload: ProductWriteDto = {
      title: raw.title.trim(),
      description: raw.description.trim() || null,
      price: Number(raw.price),
      quantityInStock: Number(raw.quantityInStock),
      categoryId: raw.categoryId,
      // Only verified URLs: uploaded to our Cloudinary and loadable, or already on the product.
      imageUrls: this.images().flatMap((i) => (i.url ? [i.url] : [])),
      isActive: raw.isActive,
    };

    const id = this.id();
    this.saving.set(true);

    (id ? this.products.update(id, payload) : this.products.create(payload)).subscribe({
      next: () => {
        this.notify.success(id ? 'Product saved.' : 'Product created.');
        void this.router.navigate(['/admin/products']);
      },
      error: () => this.saving.set(false),
    });
  }

  // One signature covers the whole batch (it stays valid for about an hour).
  private async uploadAll(items: ImageItem[]): Promise<void> {
    let sig: UploadSignatureDto;
    try {
      sig = await firstValueFrom(this.uploads.signature());
    } catch {
      for (const i of items) this.patch(i.key, { status: 'error', error: 'Could not start the upload.' });
      return;
    }
    await Promise.all(items.map((i) => this.uploadOne(i, sig)));
  }

  private async uploadOne(item: ImageItem, sig: UploadSignatureDto): Promise<void> {
    const file = item.file;
    if (!file) return;
    const key = item.key;

    try {
      let secureUrl = '';
      await new Promise<void>((resolve, reject) => {
        this.uploads.upload(file, sig).subscribe({
          next: (e) => (e.kind === 'progress' ? this.patch(key, { percent: e.percent }) : (secureUrl = e.secureUrl)),
          error: reject,
          complete: resolve,
        });
      });

      // Verify what came back: our Cloudinary account over https, and the browser can really load it.
      if (!isTrustedImageUrl(secureUrl, sig.cloudName) || !(await imageLoads(secureUrl)))
        throw new Error('The uploaded image could not be verified.');

      // The item may have been removed while it was uploading.
      if (!this.images().some((i) => i.key === key)) return;
      URL.revokeObjectURL(item.preview);
      this.patch(key, { status: 'done', url: secureUrl, preview: secureUrl, percent: 100, file: null });
    } catch (err) {
      this.patch(key, { status: 'error', error: uploadError(err) });
    }
  }

  private patch(key: number, changes: Partial<ImageItem>): void {
    this.images.update((list) => list.map((i) => (i.key === key ? { ...i, ...changes } : i)));
  }

  private load(id: string): void {
    this.loading.set(true);
    this.products.getForManage(id).subscribe({
      next: (p) => {
        this.form.setValue({
          title: p.title,
          description: p.description ?? '',
          price: p.price,
          quantityInStock: p.quantityInStock,
          categoryId: p.categoryId,
          isActive: p.isActive,
        });
        this.images.set(
          p.imageUrls.map((url) => ({ key: this.nextKey++, preview: url, url, status: 'done', percent: 100, error: null, file: null })),
        );
        this.loading.set(false);
      },
      error: (err: unknown) => {
        this.loading.set(false);
        if (err instanceof HttpErrorResponse && err.status === 404) this.notFound.set(true);
        else this.notify.error("Couldn't load the product.");
      },
    });
  }
}

interface ImageItem {
  key: number;
  /** Blob URL while uploading, the verified Cloudinary URL afterwards. */
  preview: string;
  /** Set once uploaded and verified (or loaded from the product). Only these go into the request. */
  url: string | null;
  status: 'uploading' | 'done' | 'error';
  percent: number;
  error: string | null;
  /** Kept while uploading or failed, so it can be retried. */
  file: File | null;
}

function uploadError(err: unknown): string {
  if (err instanceof HttpErrorResponse) {
    const message = (err.error as { error?: { message?: string } } | null)?.error?.message;
    return message ?? 'Upload failed.';
  }
  return err instanceof Error ? err.message : 'Upload failed.';
}
