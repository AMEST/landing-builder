export interface Block {
  id: string;
  type: string;
  props: Record<string, unknown>;
  children?: Block[];
}

export interface SeoData {
  title?: string | null;
  description?: string | null;
  ogImage?: string | null;
}

export interface Page {
  id: string;
  slug: string;
  title: string;
  domain: string | null;
  status: 'draft' | 'published';
  isHome: boolean;
  createdAt: string;
  updatedAt: string;
  publishedAt: string | null;
  seo?: SeoData | null;
  root: Block;
}

export interface PageSummary {
  id: string;
  slug: string;
  title: string;
  domain: string | null;
  status: 'draft' | 'published';
  isHome: boolean;
  createdAt: string;
  updatedAt: string;
  publishedAt: string | null;
}

export interface VirtualHost {
  id: string;
  domain: string;
  createdAt: string;
  pagesCount: number;
}

export interface UserInfo {
  id: string;
  login: string;
  role: 'admin' | 'editor' | 'manager';
  permissions: string[];
}

export interface UserRecord {
  id: string;
  login: string;
  role: UserInfo['role'];
  isProtected: boolean;
  isActive: boolean;
  revision: number;
  createdAt: string;
  updatedAt: string;
  lastLoginAt: string | null;
}

export interface PagedUsers {
  items: UserRecord[];
  total: number;
  page: number;
  pageSize: number;
}

export interface SubmissionFormOption {
  id: string;
  name: string;
  fields: { key: string; label: string }[];
}

export interface PageDomainOption {
  domain: string | null;
}

export interface LoginRequest {
  login: string;
  password: string;
}

export interface FormField {
  key: string;
  label: string;
  type: 'text' | 'email' | 'phone' | 'textarea' | 'select' | 'checkbox' | 'number' | 'date';
  required: boolean;
  placeholder?: string | null;
  options?: string[] | null;
}

export interface FieldValidation {
  maxLength?: number | null;
}

export interface TelegramConfig {
  enabled: boolean;
  chatId: string;
  template: string;
}

export interface FormNotifications {
  telegram?: TelegramConfig | null;
}

export interface AntiSpam {
  honeypotField?: string | null;
  minSubmitTimeMs?: number | null;
}

export interface Form {
  id: string;
  name: string;
  createdAt: string;
  fields: FormField[];
  submitLabel: string;
  successMessage: string;
  notifications?: FormNotifications | null;
  antiSpam?: AntiSpam | null;
}

export interface PublicForm {
  id: string;
  name: string;
  fields: FormField[];
  submitLabel: string;
  successMessage: string;
}

export interface SubmitResult {
  success: boolean;
  message: string;
}

export interface Submission {
  id: string;
  formId: string;
  pageId?: string | null;
  data: Record<string, string>;
  status: 'new' | 'processed' | 'spam';
  notes: string;
  createdAt: string;
}

export interface PagedSubmissions {
  items: Submission[];
  total: number;
  page: number;
  pageSize: number;
}

export interface SubmitResult {
  success: boolean;
  message: string;
}

export interface MediaFile {
  id: string;
  url: string;
  originalName: string;
  contentType: string;
  size: number;
  uploadDate: string;
}

export interface SiteSettings {
  siteTitle?: string | null;
  favicon?: string | null;
  customCss?: string | null;
  metaDescription?: string | null;
  ogImage?: string | null;
  language?: string | null;
  updatedAt?: string | null;
}

export interface PublicSiteSettings {
  siteTitle?: string | null;
  favicon?: string | null;
  customCss?: string | null;
  language?: string | null;
  allowUnsafeHtml?: boolean;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

export interface BackupSummary {
  pages: number;
  forms: number;
  submissions: number;
  mediaFiles: number;
}
