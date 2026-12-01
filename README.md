# ✈️ Lipad

> *Lipad* (Tagalog for **"fly"**) is a collaborative focus and study platform that turns every study session into a shared flight experience. Students book a flight, board together with a `LP-XXXX` gate code, stay focused in-flight, collaborate on a live whiteboard, and land to earn a Boarding Pass.

---

## ✨ Key Features

- **Flight-Based Focus Timer**
  - Choose from suggested routes (`25m MNL → CEB` up to `180m MNL → LAX`) or set a custom duration (`15–240` mins).
  - Duration automatically determines **route distance**, **destination**, and **flight class** (`Economy`, `Business`, `FirstClass`).
  - Uses UTC timestamps (`ActualDepartureAt` & `ExpectedArrivalAt`) so timers stay accurate even if browser tabs sleep.

- **Study Group Cabins (`LP-1234`)**
  - Create a flight or join an existing gate with a 4-digit `LP-XXXX` code.
  - **Cabin doors lock on takeoff**—new passengers cannot board mid-flight, while already-boarded passengers can safely reconnect on refresh.
  - Live **Passenger Manifest** powered by Supabase Realtime Presence.

- **Distraction-Restricted Mode & Group Turbulence**
  - **Strict Focus Mode:** Locks group chat during `InFlight` (enforced in both the UI and Supabase Row-Level Security).
  - **Tab & Window Detection:** Detects switching tabs or windows via `visibilitychange` + `window.blur`/`focus` with a **5-second grace warning**.
  - **Shared Consequences:** Leaving past the grace period adds **+30 seconds** to the group's flight timer, broadcasts a cabin alert, and shakes the cockpit.
  - **Mid-Flight Bail Out:** Abandoning an active flight forfeits your Boarding Pass and adds a `+30s` delay (auto-cancelling the flight if the last passenger bails out).

- **Real-Time Collaborative Whiteboard**
  - Smooth HTML5 `<canvas>` drawing (Pen, Colors, Eraser, Clear) synced over Supabase Realtime Broadcast.
  - Unlocks once the flight departs and stays open after landing for post-study wrap-up.
  - **Manual Peer Sync:** Copy any online teammate's board at any time after refreshing.
  - **Cloud Snapshots & Archive:** Save PNG snapshots to Supabase Storage and browse past study notes anytime on `/snapshots`.

- **Boarding Passes (`/passes`)**
  - Landing awards every onboard passenger a Boarding Pass with shared flight status (`SmoothLanding` vs. `TurbulentLanding`) and updates lifetime focus stats.

- **Ambient Cabin Audio**
  - Built-in multi-track looping audio mixer (*Cabin White Noise*, *Rain on Runway*, *Midnight Terminal*) with individual volume controls.

---

## 🛠️ Tech Stack

- **Frontend:** Blazor WebAssembly Standalone (`.NET`), Tailwind CSS v4
- **Backend-as-a-Service:** [Supabase](https://supabase.com/) (`Supabase` .NET SDK)
  - **Auth:** Email & Password with browser `localStorage` session persistence
  - **Database:** PostgreSQL with Row-Level Security (RLS)
  - **Realtime:** Postgres Changes, Presence, and Broadcast channels
  - **Storage:** Public `whiteboards` bucket for saved PNG snapshots
- **Browser Interop:** Vanilla JS (`wwwroot/js/lipadInterop.js`) for `<canvas>`, audio playback, and focus/visibility listeners

---

## 📁 Project Structure

```text
Lipad/
├── Components/
│   ├── RedirectToLogin.razor
│   └── SharedWhiteboard.razor
├── Layout/
│   └── MainLayout.razor
├── Models/
│   ├── Constants/        # FlightStatuses, FlightClasses, PassengerStatuses, MessageTypes, LandingGrades
│   ├── Database/         # PostgREST BaseModel classes (Profile, Flight, FlightPassenger, etc.)
│   ├── Forms/            # EditForm DataAnnotations & Regex validation models
│   └── Realtime/         # Presence, Broadcast packets, Timer, Audio, Route presets
├── Pages/
│   ├── BoardingPasses.razor
│   ├── FlightRoom.razor
│   ├── Home.razor
│   ├── Login.razor
│   ├── Register.razor
│   └── Snapshots.razor
├── Services/
│   ├── AmbientAudioService.cs
│   ├── AuthService.cs
│   ├── BoardingPassService.cs
│   ├── BrowserSessionHandler.cs
│   ├── DistractionService.cs
│   ├── FlightRealtimeService.cs
│   ├── FlightRouteCatalog.cs
│   ├── FlightService.cs
│   ├── SupabaseAuthStateProvider.cs
│   └── WhiteboardService.cs
├── Styles/
│   └── input.css         # Tailwind v4 entry + custom animations & Blazor validation styles
└── wwwroot/
    ├── appsettings.json  # Supabase URL & Publishable/Anon Key
    ├── audio/            # Ambient MP3 tracks
    ├── css/app.css       # Compiled Tailwind output
    ├── index.html
    └── js/lipadInterop.js
```

---

## 🚀 Getting Started

### 1. Prerequisites
- [.NET SDK](https://dotnet.microsoft.com/) (matching your target framework, e.g. `.NET 8+`)
- A [Supabase](https://supabase.com/) project
- Tailwind CSS v4 CLI (or Node.js + `@tailwindcss/cli`)

### 2. Configure Supabase
1. In your Supabase Dashboard, go to **Authentication → Providers → Email** and turn **Confirm email** **OFF** (for instant check-in after registration).
2. Open the **SQL Editor** and run the project's schema script to create:
   - Tables: `profiles`, `flights`, `flight_passengers`, `flight_messages`, `whiteboard_snapshots`, `boarding_passes`
   - Row-Level Security (RLS) policies (including `DELETE` on `flight_passengers` for leaving during boarding)
   - Realtime replication on `flights`, `flight_passengers`, and `flight_messages`
   - Storage bucket `whiteboards` (`public`) with `SELECT` and `INSERT` policies on `storage.objects`

### 3. Add App Configuration
Create `wwwroot/appsettings.json` using your Supabase **Project URL** and **Publishable / Anon Key** *(never use the `service_role` key in Blazor WASM)*:

```json
{
  "Supabase": {
    "Url": "https://YOUR_PROJECT_ID.supabase.co",
    "Key": "YOUR_PUBLISHABLE_OR_ANON_KEY"
  }
}
```

### 4. Add Ambient Audio Files
Place three `.mp3` files inside `wwwroot/audio/`:
- `wwwroot/audio/cabin-hum.mp3`
- `wwwroot/audio/runway-rain.mp3`
- `wwwroot/audio/lofi-terminal.mp3`

### 5. Run Locally
Open two terminals in the project root:

**Terminal 1 — Tailwind CSS Watcher:**
```bash
npx @tailwindcss/cli -i ./Styles/input.css -o ./wwwroot/css/app.css --watch
```

**Terminal 2 — Blazor WebAssembly:**
```bash
dotnet watch run
```

---

## 📝 Architecture Notes
- **No custom ASP.NET backend:** The app compiles to static WebAssembly files and communicates directly with Supabase over HTTPS and WebSockets.
- **Honor-system focus detection:** Browser APIs (`visibilitychange` and `window.blur`) detect switching tabs or leaving the browser window; hard-closing the browser tab disconnects Realtime Presence automatically.
- **Last-person-out cleanup:** If the final active passenger bails out mid-flight, the flight is automatically marked `Cancelled` while saved whiteboard snapshots remain accessible in `/snapshots`.