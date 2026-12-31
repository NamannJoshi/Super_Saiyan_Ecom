// TypeScript mirrors of the API's DTOs (SuperSaiyanEcom.Application/Models). The API serialises
// camelCase, enums as their names, and DateTime as ISO-8601 strings.

export type UserRole = 'User' | 'Admin';
export type OrderStatus = 'Pending' | 'Processing' | 'Shipping' | 'Delivered' | 'Cancelled';
export type CartStatus = 'Active' | 'Inactive';

export const ORDER_STATUSES: readonly OrderStatus[] = ['Pending', 'Processing', 'Shipping', 'Delivered', 'Cancelled'];

// ---- Paging ----
export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface CursorResult<T> {
  items: T[];
  /** Null on the last page. */
  nextCursor: string | null;
}

// ---- Users & auth ----
export interface UserReadDto {
  id: string;
  username: string;
  email: string;
  profileImageUrl: string | null;
  role: UserRole;
  createdAt: string;
  updatedAt: string | null;
}

export interface UserWriteDto {
  username: string;
  email: string;
  /** Required on create; leave empty on update to keep the current password. */
  password?: string | null;
  profileImageUrl?: string | null;
}

export interface AuthResponse {
  /** When the access-token cookie lapses. The tokens themselves are HttpOnly cookies. */
  expiresAt: string;
  user: UserReadDto;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  username: string;
  email: string;
  password: string;
}

export interface ForgotPasswordRequest {
  email: string;
}

export interface ResetPasswordRequest {
  userId: string;
  token: string;
  newPassword: string;
  confirmNewPassword: string;
}

// ---- Catalogue ----
export interface ProductReadDto {
  id: string;
  title: string;
  description: string | null;
  price: number;
  isActive: boolean;
  quantityInStock: number;
  categoryId: string;
  categoryName: string | null;
  imageUrls: string[];
  createdAt: string;
  updatedAt: string | null;
}

/** GET /api/products/:id: the product plus recommendations, best match first. */
export interface ProductDetailDto extends ProductReadDto {
  similarProducts: ProductReadDto[];
  frequentlyBoughtTogether: ProductReadDto[];
}

export interface ProductWriteDto {
  title: string;
  description: string | null;
  price: number;
  isActive: boolean;
  quantityInStock: number;
  categoryId: string;
  imageUrls: string[];
}

/** Short-lived parameters for one signed direct upload to Cloudinary (POST /api/uploads/signature). */
export interface UploadSignatureDto {
  cloudName: string;
  apiKey: string;
  timestamp: number;
  folder: string;
  allowedFormats: string;
  maxBytes: number;
  signature: string;
}

export interface ProductCategoryReadDto {
  id: string;
  name: string;
  isActive: boolean;
  imageUrl: string | null;
  parentCategoryId: string | null;
  createdAt: string;
  updatedAt: string | null;
}

export interface ProductCategoryWriteDto {
  name: string;
  isActive: boolean;
  imageUrl: string | null;
  parentCategoryId: string | null;
}

export interface ReviewReadDto {
  id: string;
  commentBody: string;
  rating: number;
  userId: string;
  username: string | null;
  productId: string;
  createdAt: string;
  updatedAt: string | null;
}

export interface ReviewWriteDto {
  commentBody: string;
  rating: number;
  /** Ignored by the API: the author always comes from the session. */
  userId: string;
  productId: string;
}

// ---- Cart ----
export interface CartItemDto {
  productId: string;
  productTitle: string;
  imageUrl: string | null;
  quantity: number;
  price: number;
  lineTotal: number;
}

export interface CartDto {
  userId: string;
  status: CartStatus;
  shippingAddressId: string | null;
  /** One page of lines; totalCount is the number of lines in the whole cart. */
  cartItems: PagedResult<CartItemDto>;
  /** Over the whole cart, not just this page. */
  subTotal: number;
}

export interface CartWriteDto {
  productId: string;
  quantity: number;
}

// ---- Addresses ----
export interface ShippingAddressWriteDto {
  recipientName: string;
  phone: string;
  houseNo: string;
  street: string;
  city: string;
  state: string;
  postalCode: string;
  country: string;
}

export interface ShippingAddressReadDto extends ShippingAddressWriteDto {
  id: string;
}

/** The delivery address as copied onto an order at checkout. */
export type ShippingInfoDto = ShippingAddressWriteDto;

// ---- Orders & payments ----
export interface OrderItemDto {
  productId: string;
  productName: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
}

export interface OrderDto {
  id: string;
  orderNumber: string;
  status: OrderStatus;
  totalPrice: number;
  createdAt: string;
  /** A Pending order must be paid before this. */
  expiresAt: string;
  shipTo: ShippingInfoDto | null;
  orderItems: OrderItemDto[];
}

export interface CheckoutSessionDto {
  orderId: string;
}

// ---- Errors (RFC 9457 problem+json) ----
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  traceId?: string;
  /** Present on model-validation failures: field name -> messages. */
  errors?: Record<string, string[]>;
}
