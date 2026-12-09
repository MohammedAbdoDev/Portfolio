export interface Project {
  id: string;
  title: string;
  slug: string;
  summary: string;
  description: string;
  coverImageUrl: string | null;
  repositoryUrl: string | null;
  demoUrl: string | null;
  isFeatured: boolean;
  isPublished: boolean;
  displayOrder: number;
  publishedAtUtc: string | null;
  createdAtUtc: string;
}

export interface CreateProjectRequest {
  title: string;
  slug: string;
  summary: string;
  description: string;
  coverImageUrl: string | null;
  repositoryUrl: string | null;
  demoUrl: string | null;
}

export interface UpdateProjectRequest
  extends CreateProjectRequest {
  isFeatured: boolean;
  displayOrder: number;
}
