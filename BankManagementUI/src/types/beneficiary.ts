export interface BeneficiaryResponse {
  id: number;
  customerId: number;
  beneficiaryAccountId: number;
  accountNumber: string;
  accountType: string;
  nickname: string;
  isActive: boolean;
  createdAt: string;
}

export interface BeneficiaryCreateRequest {
  beneficiaryAccountId: number;
  nickname: string;
}

export interface BeneficiaryUpdateRequest {
  nickname: string;
}
