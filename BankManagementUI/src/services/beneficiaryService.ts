import api from "./api";
import type {
  BeneficiaryCreateRequest,
  BeneficiaryResponse,
  BeneficiaryUpdateRequest,
} from "../types/beneficiary";

export async function getBeneficiaries(
  customerId: number,
  signal?: AbortSignal,
): Promise<BeneficiaryResponse[]> {
  const response = await api.get<BeneficiaryResponse[]>(
    `/Beneficiaries/${customerId}`,
    { signal },
  );
  return response.data;
}

export async function getBeneficiary(
  customerId: number,
  beneficiaryId: number,
  signal?: AbortSignal,
): Promise<BeneficiaryResponse> {
  const response = await api.get<BeneficiaryResponse>(
    `/Beneficiaries/${customerId}/${beneficiaryId}`,
    { signal },
  );
  return response.data;
}

export async function addBeneficiary(
  customerId: number,
  request: BeneficiaryCreateRequest,
): Promise<BeneficiaryResponse> {
  const response = await api.post<BeneficiaryResponse>(
    `/Beneficiaries/${customerId}`,
    request,
  );
  return response.data;
}

export async function updateBeneficiary(
  customerId: number,
  beneficiaryId: number,
  request: BeneficiaryUpdateRequest,
): Promise<BeneficiaryResponse> {
  const response = await api.put<BeneficiaryResponse>(
    `/Beneficiaries/${customerId}/${beneficiaryId}`,
    request,
  );
  return response.data;
}

export async function removeBeneficiary(
  customerId: number,
  beneficiaryId: number,
): Promise<void> {
  await api.delete(`/Beneficiaries/${customerId}/${beneficiaryId}`);
}
