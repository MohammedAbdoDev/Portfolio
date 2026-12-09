
import {
    useCallback,
    useEffect,
    useMemo,
    useState,
    type ReactNode,
} from "react";

import type {
    AuthResponse,
    CurrentUser,
    LoginRequest,
} from "./types";

import {
    getCurrentUser,
    login as loginService,
    logout as logoutService,
    restoreSession,
} from "./services/authService";

import { tokenStore } from "./tokenStore";

import {
    AuthContext,
    type AuthContextValue,
} from "./AuthContextDefinition";

interface AuthProviderProps {
    children: ReactNode;
}

export function AuthProvider({ children }: AuthProviderProps) {
    const [user, setUser] = useState<CurrentUser | null>(null);
    const [isLoading, setIsLoading] = useState(true);

    const loadUser = useCallback(async () => {
        try {
            const currentUser = await getCurrentUser();
            setUser(currentUser);
        } catch {
            tokenStore.clear();
            setUser(null);
        }
    }, []);

    useEffect(() => {
        let active = true;

        async function initializeAuth() {
            try {
                const restored = await restoreSession();

                if (restored && active) {
                    await loadUser();
                }
            } finally {
                if (active) {
                    setIsLoading(false);
                }
            }
        }

        void initializeAuth();

        return () => {
            active = false;
        };
    }, [loadUser]);

    const login = useCallback(
        async (credentials: LoginRequest) => {
            const result: AuthResponse = await loginService(credentials);

            setUser({
                userId: result.userId,
                email: result.email,
                roles: result.roles,
            });
        },
        [],
    );

    const logout = useCallback(async () => {
        try {
            await logoutService();
        } finally {
            tokenStore.clear();
            setUser(null);
        }
    }, []);

    const isAdmin = user?.roles.includes("Admin") ?? false;

    const value = useMemo<AuthContextValue>(
        () => ({
            user,
            isAuthenticated: user !== null,
            isLoading,
            isAdmin,
            login,
            logout,
        }),
        [user, isLoading, isAdmin, login, logout],
    );

    return (
        <AuthContext.Provider value={value}>
            {children}
        </AuthContext.Provider>
    );
}
