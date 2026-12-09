import { apiRequest } from "../../../services/api/apiClient";

import type {
  Project,
  CreateProjectRequest,
  UpdateProjectRequest,
} from "../types/project";

export const projectService = {
  getPublished: (): Promise<Project[]> =>
    apiRequest<Project[]>("/api/projects"),

  getBySlug: (slug: string): Promise<Project> =>
    apiRequest<Project>(
      `/api/projects/${encodeURIComponent(slug)}`,
    ),

  getAllForAdmin: (): Promise<Project[]> =>
    apiRequest<Project[]>("/api/admin/projects", {
      authenticated: true,
    }),

  getByIdForAdmin: (id: string): Promise<Project> =>
    apiRequest<Project>(`/api/admin/projects/${id}`, {
      authenticated: true,
    }),

  create: (request: CreateProjectRequest): Promise<Project> =>
    apiRequest<Project>("/api/admin/projects", {
      method: "POST",
      authenticated: true,
      body: JSON.stringify(request),
    }),

  update: (
    id: string,
    request: UpdateProjectRequest,
  ): Promise<Project> =>
    apiRequest<Project>(`/api/admin/projects/${id}`, {
      method: "PUT",
      authenticated: true,
      body: JSON.stringify(request),
    }),

  delete: (id: string): Promise<void> =>
    apiRequest<void>(`/api/admin/projects/${id}`, {
      method: "DELETE",
      authenticated: true,
    }),

  publish: (id: string): Promise<void> =>
    apiRequest<void>(`/api/admin/projects/${id}/publish`, {
      method: "POST",
      authenticated: true,
    }),
};
