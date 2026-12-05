export interface BankAccountResponse {
  id: number;
  accountNumber: string;
  accountType: string;
  balance: number;
  customerId: number;
  isActive: boolean;
  createdAt: string;
}
