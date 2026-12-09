
export interface CreateContactMessageRequest {
    name: string;
    email: string;
    subject: string;
    message: string;
}

export interface CreateContactMessageResponse {
    message: string;
}
