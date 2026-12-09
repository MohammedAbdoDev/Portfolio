
import { createContext } from "react";
import type { CurrentUser, LoginRequest } from "./types";

export interface AuthContextValue {
    user: CurrentUser | null;
    isAuthenticated: boolean;
    isLoading: boolean;
    isAdmin: boolean;
    login: (credentials: LoginRequest) => Promise<void>;
    logout: () => Promise<void>;
}

export const AuthContext = createContext<
    AuthContextValue | undefined
>(undefined);
