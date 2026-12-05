import api from "./api";
import type {
  CustomerCreateRequest,
  CustomerResponse,
  CustomerUpdateRequest,
} from "../types/customer";

export async function getMyCustomerProfile(
  signal?: AbortSignal,
): Promise<CustomerResponse> {
  const response = await api.get<CustomerResponse>("/Customers/me", { signal });
  return response.data;
}

export async function getCustomers(
  signal?: AbortSignal,
): Promise<CustomerResponse[]> {
  const response = await api.get<CustomerResponse[]>("/Customers", { signal });
  return response.data;
}

export async function getCustomer(
  customerId: number,
  signal?: AbortSignal,
): Promise<CustomerResponse> {
  const response = await api.get<CustomerResponse>(
    `/Customers/${customerId}`,
    { signal },
  );
  return response.data;
}

export async function createCustomer(
  request: CustomerCreateRequest,
): Promise<CustomerResponse> {
  const response = await api.post<CustomerResponse>("/Customers", request);
  return response.data;
}

export async function updateCustomer(
  customerId: number,
  request: CustomerUpdateRequest,
): Promise<CustomerResponse> {
  const response = await api.put<CustomerResponse>(
    `/Customers/${customerId}`,
    request,
  );
  return response.data;
}

export async function deleteCustomer(customerId: number): Promise<void> {
  await api.delete(`/Customers/${customerId}`);
}
