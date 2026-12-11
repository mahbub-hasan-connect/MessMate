# MessMate client

React + TypeScript + MUI frontend for the MessMate API. See the main [README](../README.md) for how to run it.

- `src/api/` – fetch wrapper (adds the JWT, reads ProblemDetails errors), endpoint functions and response types
- `src/auth/AppContext.tsx` – signed-in state, selected mess and month
- `src/pages/` – one file per screen (Dashboard, Meals, Bazar, Deposits, Members, sign-in, profile, mess picker)
