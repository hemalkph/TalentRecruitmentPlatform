// Organization & department types, mirroring the backend DTOs (camelCase JSON).

export interface Organization {
  id: string;
  name: string;
  description: string | null;
  websiteUrl: string | null;
  headquartersLocation: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface Department {
  id: string;
  organizationId: string;
  name: string;
  description: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
}
