
import { apiRequest } from "../../../services/api/apiClient";
import type {
    CreateContactMessageRequest,
    CreateContactMessageResponse,
} from "../types/contact";

export const contactService = {
    createMessage(
        request: CreateContactMessageRequest,
    ): Promise<CreateContactMessageResponse> {
        return apiRequest<CreateContactMessageResponse>(
            "/api/contact",
            {
                method: "POST",
                body: JSON.stringify(request),
                authenticated: false,
            },
        );
    },
};
