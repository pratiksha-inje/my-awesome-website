export interface CartItem {
  productId: number;
  productName?: string;
  productImageUrl?: string;
  quantity: number;
  unitPrice: number;
  totalPrice?: number;
}

export interface CartSummary {
  userId: number;
  items: CartItem[];
  totalAmount: number;
}
