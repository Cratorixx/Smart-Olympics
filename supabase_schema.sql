-- ============================================================================
-- Smart Olympics — Supabase PostgreSQL Schema, Relationships, Seed Data & RLS
-- Run this entire script once in your Supabase Dashboard -> SQL Editor -> New Query
-- ============================================================================

-- 1. USER PROFILES
CREATE TABLE IF NOT EXISTS public.user_profiles (
    handle TEXT PRIMARY KEY,
    display_name TEXT NOT NULL,
    initials TEXT NOT NULL,
    title TEXT NOT NULL,
    bio TEXT NOT NULL,
    global_rank INT NOT NULL DEFAULT 1,
    gold_medals INT NOT NULL DEFAULT 0,
    silver_medals INT NOT NULL DEFAULT 0,
    bronze_medals INT NOT NULL DEFAULT 0,
    shame_strikes INT NOT NULL DEFAULT 0,
    earned_badges TEXT[] NOT NULL DEFAULT ARRAY[]::TEXT[]
);

-- 2. ANNOUNCEMENTS
CREATE TABLE IF NOT EXISTS public.announcements (
    id TEXT PRIMARY KEY,
    tag TEXT NOT NULL,
    title TEXT NOT NULL,
    summary TEXT NOT NULL,
    posted_at TEXT NOT NULL,
    accent_color TEXT NOT NULL DEFAULT 'sage',
    sort_order INT NOT NULL DEFAULT 0
);

-- 3. CHALLENGES
CREATE TABLE IF NOT EXISTS public.challenges (
    id TEXT PRIMARY KEY,
    code TEXT NOT NULL UNIQUE,
    title TEXT NOT NULL,
    short_objective TEXT NOT NULL,
    problem_statement TEXT NOT NULL,
    category TEXT NOT NULL,
    difficulty TEXT NOT NULL,
    overkill_multiplier DOUBLE PRECISION NOT NULL DEFAULT 8.5,
    primary_constraint TEXT NOT NULL,
    rules_and_constraints TEXT[] NOT NULL DEFAULT ARRAY[]::TEXT[],
    submission_guidelines TEXT NOT NULL,
    submission_count INT NOT NULL DEFAULT 0,
    is_featured BOOLEAN NOT NULL DEFAULT FALSE
);

-- 4. SUBMISSIONS (Foreign keys -> challenges.id & user_profiles.handle)
CREATE TABLE IF NOT EXISTS public.submissions (
    id TEXT PRIMARY KEY,
    challenge_id TEXT NOT NULL REFERENCES public.challenges(id) ON DELETE CASCADE,
    challenge_code TEXT NOT NULL,
    challenge_title TEXT NOT NULL,
    title TEXT NOT NULL,
    author_handle TEXT NOT NULL REFERENCES public.user_profiles(handle) ON DELETE CASCADE,
    summary TEXT NOT NULL,
    justification TEXT NOT NULL,
    tech_stack TEXT[] NOT NULL DEFAULT ARRAY[]::TEXT[],
    repo_url TEXT NOT NULL,
    estimated_monthly_cloud_bill INT NOT NULL DEFAULT 0,
    submitted_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    status TEXT NOT NULL DEFAULT 'PendingReview',
    peer_overkill_score DOUBLE PRECISION NOT NULL DEFAULT 0,
    peer_votes_count INT NOT NULL DEFAULT 0,
    awarded_medal TEXT
);

-- 5. HALL OF SHAME ENTRIES (Foreign key -> submissions.id nullable for historical seed entries)
CREATE TABLE IF NOT EXISTS public.shame_entries (
    id TEXT PRIMARY KEY,
    submission_id TEXT REFERENCES public.submissions(id) ON DELETE SET NULL,
    badge TEXT NOT NULL DEFAULT 'FLAGGED: TOO SIMPLE',
    author_handle TEXT NOT NULL,
    challenge_code TEXT NOT NULL,
    offending_title TEXT NOT NULL,
    judge_roast TEXT NOT NULL,
    respects_paid INT NOT NULL DEFAULT 1,
    disqualified_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- 6. LEADERBOARD STANDINGS (Foreign key -> user_profiles.handle)
CREATE TABLE IF NOT EXISTS public.leaderboard_entries (
    handle TEXT PRIMARY KEY REFERENCES public.user_profiles(handle) ON DELETE CASCADE,
    rank INT NOT NULL,
    display_name TEXT NOT NULL,
    signature_solution TEXT NOT NULL,
    gold_medals INT NOT NULL DEFAULT 0,
    silver_medals INT NOT NULL DEFAULT 0,
    bronze_medals INT NOT NULL DEFAULT 0,
    avg_monthly_cloud_cost INT NOT NULL DEFAULT 0,
    overkill_score DOUBLE PRECISION NOT NULL DEFAULT 0
);

-- Helpful indexes for common queries
CREATE INDEX IF NOT EXISTS idx_submissions_status ON public.submissions(status);
CREATE INDEX IF NOT EXISTS idx_submissions_author ON public.submissions(author_handle);
CREATE INDEX IF NOT EXISTS idx_submissions_challenge ON public.submissions(challenge_id);
CREATE INDEX IF NOT EXISTS idx_shame_disqualified_at ON public.shame_entries(disqualified_at DESC);

-- ============================================================================
-- ROW LEVEL SECURITY (RLS) & LEAST-PRIVILEGE POLICIES FOR PUBLIC ANON KEY
-- ============================================================================
ALTER TABLE public.user_profiles ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.announcements ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.challenges ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.submissions ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.shame_entries ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.leaderboard_entries ENABLE ROW LEVEL SECURITY;

-- Drop policies first so this script is safely re-runnable
DROP POLICY IF EXISTS "Public read announcements" ON public.announcements;
DROP POLICY IF EXISTS "Public read challenges" ON public.challenges;
DROP POLICY IF EXISTS "Public read leaderboard" ON public.leaderboard_entries;
DROP POLICY IF EXISTS "Public read profiles" ON public.user_profiles;
DROP POLICY IF EXISTS "Public update active athlete profile" ON public.user_profiles;
DROP POLICY IF EXISTS "Public read submissions" ON public.submissions;
DROP POLICY IF EXISTS "Public insert submissions" ON public.submissions;
DROP POLICY IF EXISTS "Public update submissions" ON public.submissions;
DROP POLICY IF EXISTS "Public delete own submissions" ON public.submissions;
DROP POLICY IF EXISTS "Public read shame entries" ON public.shame_entries;
DROP POLICY IF EXISTS "Public insert shame entries" ON public.shame_entries;
DROP POLICY IF EXISTS "Public update shame respects" ON public.shame_entries;

-- Read-only reference tables (announcements, challenges, leaderboard)
CREATE POLICY "Public read announcements"
    ON public.announcements FOR SELECT TO anon USING (true);

CREATE POLICY "Public read challenges"
    ON public.challenges FOR SELECT TO anon USING (true);

CREATE POLICY "Public read leaderboard"
    ON public.leaderboard_entries FOR SELECT TO anon USING (true);

-- User profiles: read all, update only the active athlete profile (@byte_alchemist)
CREATE POLICY "Public read profiles"
    ON public.user_profiles FOR SELECT TO anon USING (true);

CREATE POLICY "Public update active athlete profile"
    ON public.user_profiles FOR UPDATE TO anon
    USING (handle = '@byte_alchemist')
    WITH CHECK (handle = '@byte_alchemist');

-- Submissions: full CRUD (delete restricted to active athlete's own submissions)
CREATE POLICY "Public read submissions"
    ON public.submissions FOR SELECT TO anon USING (true);

CREATE POLICY "Public insert submissions"
    ON public.submissions FOR INSERT TO anon WITH CHECK (true);

CREATE POLICY "Public update submissions"
    ON public.submissions FOR UPDATE TO anon USING (true) WITH CHECK (true);

CREATE POLICY "Public delete own submissions"
    ON public.submissions FOR DELETE TO anon USING (author_handle = '@byte_alchemist');

-- Hall of Shame: read, insert (when flagged), update (for Press F counter)
CREATE POLICY "Public read shame entries"
    ON public.shame_entries FOR SELECT TO anon USING (true);

CREATE POLICY "Public insert shame entries"
    ON public.shame_entries FOR INSERT TO anon WITH CHECK (true);

CREATE POLICY "Public update shame respects"
    ON public.shame_entries FOR UPDATE TO anon USING (true) WITH CHECK (true);

-- ============================================================================
-- SEED DATA
-- ============================================================================
INSERT INTO public.user_profiles (handle, display_name, initials, title, bio, global_rank, gold_medals, silver_medals, bronze_medals, shame_strikes, earned_badges)
VALUES
    ('@byte_alchemist', 'Alex "Overkill" Rivera', 'BA', 'Grandmaster of Unnecessary Abstraction',
     'Why write 3 lines of clean code when 14 Docker containers, a Kafka topic, and a custom Rust operator can accomplish the same thing in 1.8 seconds?',
     1, 7, 2, 1, 0, ARRAY['7x GOLD MEDALIST', 'CERTIFIED K8S ABUSER', '0 SIMPLICITY STRIKES', 'CLOUD BILL CHAMPION']),
    ('@k8s_overlord', 'Maya Lin', 'KO', 'Kubernetes Service Mesh Architect',
     'If it runs in a single container, it is not production-ready.', 2, 5, 4, 2, 0, ARRAY['5x GOLD MEDALIST', 'ISTIO EVANGELIST']),
    ('@async_sorcerer', 'Devon Brooks', 'AS', 'Cryptographic CSS Engineer',
     'Bringing zero-knowledge consensus to everyday frontend widgets.', 3, 3, 3, 5, 0, ARRAY['BLOCKCHAIN PIONEER']),
    ('@null_pointer_pro', 'Sora Tanaka', 'NP', 'Quantum Frontend Engineer',
     'Simulating 100,000 universes before checking off Buy Milk.', 4, 2, 4, 3, 0, ARRAY['MONTE CARLO MASTER']),
    ('@rust_evangelist', 'Liam Vance', 'RE', 'Zero-Copy Microservice Specialist',
     'Rewriting 1 + 1 in memory-safe distributed Rust.', 5, 2, 2, 4, 0, ARRAY['FEARLESS CONCURRENCY']),
    ('@yaml_whisperer', 'Elena Cruz', 'YW', 'Enterprise Helm Maintainer',
     '47 YAML files is a healthy starting point for any button.', 6, 1, 3, 2, 0, ARRAY['YAML ARCHITECT']),
    ('@cloud_bankrupt', 'Noah Patel', 'CB', 'Multi-Region Billing Legend',
     'Dedicated availability zones for every punctuation mark.', 7, 1, 1, 4, 1, ARRAY['PEAK CLOUD BURN'])
ON CONFLICT (handle) DO NOTHING;

INSERT INTO public.announcements (id, tag, title, summary, posted_at, accent_color, sort_order)
VALUES
    ('ann-1', 'LIVE SEASON 4', 'New Event Open: "Hello World via Satellite Mesh"',
     'Minimum 4 microservices, 1 message broker, and an orbital relay simulator required. Plain console output results in immediate Hall of Shame exile.',
     '2 hours ago', 'coral', 1),
    ('ann-2', 'JUDGING UPDATE', 'Peer Judging Hall Queue Is Now Open',
     'Help evaluate fresh over-engineered entries with the trained ML.NET AI Judge and flag any suspiciously clean code before the Season 4 medal ceremony.',
     'Yesterday', 'sage', 2),
    ('ann-3', 'RULE CLARIFICATION', 'Modulo Operator (%) Officially Banned in CH-002',
     'Following multiple incidents of reasonable programming, the committee has permanently outlawed `%` in the IsEven() arena.',
     '3 days ago', 'marigold', 3)
ON CONFLICT (id) DO NOTHING;

INSERT INTO public.challenges (id, code, title, short_objective, problem_statement, category, difficulty, overkill_multiplier, primary_constraint, rules_and_constraints, submission_guidelines, submission_count, is_featured)
VALUES
    ('hello-world-satellite', 'CH-001', 'Hello World via Satellite Mesh',
     'Print ''Hello World'' using at least 4 microservices, Kafka, and a simulated orbital relay.',
     'Your objective is to display the string "Hello, World!" to the user. Direct console output or plain HTML rendering is strictly forbidden and results in immediate exile to the Hall of Shame. Route the greeting through an absurdly resilient, cloud-native distributed pipeline.',
     'DistributedSystems', 'EnterpriseNightmare', 9.8, 'Min 5 Docker containers & 1 message broker',
     ARRAY[
        '[REQ] Minimum of 4 decoupled microservices communicating asynchronously.',
        '[REQ] At least one message broker (Kafka, RabbitMQ, or simulated carrier pigeon queue).',
        '[REQ] Must include a health-check dashboard monitoring ''Hello'' and ''World'' separately.',
        '[BAN] Using Console.WriteLine("Hello, World!") directly triggers instant Hall of Shame.'
     ],
     'Include a GitHub repository URL, an architecture overview (the more arrows the better), your estimated monthly cloud bill, and a satirical justification for why a 13-character string needed Kubernetes.',
     142, true),
    ('neural-net-iseven', 'CH-002', 'Neural Net IsEven()',
     'Determine if a 1-digit integer is even using a custom ML pipeline and distributed cache.',
     'Given an integer between 0 and 9, return true if it is even and false if it is odd. Any arithmetic remainder, bitwise AND, or lookup table under 500MB is considered cowardly and disqualifying.',
     'AiMlOverkill', 'RubeGoldberg', 9.4, 'Zero modulo (%) or bitwise (&) operators allowed',
     ARRAY[
        '[REQ] Must involve at least one neural network, embedding model, or Monte Carlo classifier.',
        '[REQ] Results must be cached in an external key-value store with a TTL policy.',
        '[REQ] Must output a confidence interval alongside the boolean answer.',
        '[BAN] Writing `n % 2 == 0` or `(n & 1) == 0` results in permanent Hall of Shame placement.'
     ],
     'Provide your model architecture summary, inference latency (higher is funnier), and cloud GPU estimate.',
     98, true),
    ('blockchain-dark-mode', 'CH-003', 'Blockchain Dark Mode Toggle',
     'Toggle a webpage theme only after reaching 3-node proof-of-work consensus.',
     'Build a theme switch that toggles between light and dark mode. However, user preferences cannot be trusted to localStorage—every click must mine a block and reach consensus across at least three validator nodes.',
     'FrontendMadness', 'Absurd', 8.9, 'Min 3 consensus validator nodes per click',
     ARRAY[
        '[REQ] Clicking the theme toggle must mine a SHA-256 nonce before CSS updates.',
        '[REQ] Display a live block explorer showing every historical theme toggle.',
        '[REQ] Emit a gas-fee receipt modal for switching to dark mode.',
        '[BAN] Direct CSS class toggling without cryptographic proof is banned.'
     ],
     'Share your live demo or repo and note the average watt-hours consumed per theme toggle.',
     76, true),
    ('microservice-calculator', 'CH-004', 'Microservice Calculator (1 + 1)',
     'Compute 1 + 1 using gRPC, a GraphQL federation gateway, and event sourcing.',
     'Compute the sum of two single-digit integers. Addition must never occur inside the same process that received the request; each operand must travel through separate bounded contexts with full audit logging.',
     'DistributedSystems', 'EnterpriseNightmare', 9.6, 'Total round-trip latency must exceed 800ms',
     ARRAY[
        '[REQ] Separate AdditionService, LeftOperandService, and RightOperandService.',
        '[REQ] Persist every arithmetic operation as an immutable domain event.',
        '[REQ] Total latency must be at least 800ms to prove enterprise rigor.',
        '[BAN] Native `+` inside a controller without an event bus is forbidden.'
     ],
     'Document your bounded contexts, retry policies, and circuit breakers for adding 1 + 1.',
     114, false),
    ('quantum-todo-checkbox', 'CH-005', 'Quantum Todo Checkbox',
     'Checking a todo box runs a Monte Carlo simulation in WebAssembly before updating state.',
     'Implement a single todo checkbox. Before the checkbox is allowed to enter the ''checked'' state, it must collapse from a superposition via 100,000 simulated trials.',
     'FrontendMadness', 'RubeGoldberg', 8.7, 'Must run a physics or Monte Carlo simulation',
     ARRAY[
        '[REQ] Checkbox state must remain ''undetermined'' while simulation runs.',
        '[REQ] Include a live convergence chart for checking off ''Buy Milk''.',
        '[BAN] Plain `<input type=''checkbox'' />` without state-machine orchestration.'
     ],
     'Include a breakdown of your state machine transitions and simulation runtime.',
     63, false),
    ('smart-toaster-alarm', 'CH-006', 'Cloud-Native 5-Second Timer',
     'Schedule a 5-second countdown using MQTT brokers and multi-region cloud functions.',
     'Count down 5 seconds and ring a bell. Local timers (`Task.Delay` or `setTimeout`) are strictly prohibited—each second must be ticked by a different cloud region.',
     'HardwareIoT', 'Absurd', 8.5, 'At least 3 simulated cloud regions per countdown',
     ARRAY[
        '[REQ] Each 1-second tick must publish an MQTT telemetry packet.',
        '[REQ] Failover region required in case Second #3 experiences downtime.',
        '[BAN] Local sleep/delay functions are strictly forbidden.'
     ],
     'Submit your region failover diagram and MQTT topic hierarchy.',
     51, false)
ON CONFLICT (id) DO NOTHING;

INSERT INTO public.submissions (id, challenge_id, challenge_code, challenge_title, title, author_handle, summary, justification, tech_stack, repo_url, estimated_monthly_cloud_bill, submitted_at, status, peer_overkill_score, peer_votes_count, awarded_medal)
VALUES
    ('sub-101', 'neural-net-iseven', 'CH-002', 'Neural Net IsEven()',
     'DeepParity-7B: Distributed Transformer for Checking If 4 Is Even', '@byte_alchemist',
     'Converts the integer to an audio waveform, transcribes it back to text, queries a 7B model behind Envoy, and caches the boolean in a 3-node Redis cluster.',
     'Modulo operators lack observability, distributed tracing, and executive buy-in. By converting 4 into spoken audio and transcribing it back across 6 containers, we achieve enterprise-grade parity assurance.',
     ARRAY['PyTorch', 'Kubernetes', 'Redis Cluster', 'gRPC', 'Terraform', 'Envoy'],
     'https://github.com/smart-olympics/deep-parity-7b', 1840, NOW() - INTERVAL '24 minutes', 'PendingReview', 96.4, 12, 'GOLD MEDAL'),
    ('sub-102', 'hello-world-satellite', 'CH-001', 'Hello World via Satellite Mesh',
     'OrbitalGreet-Fabric: 14-Pod Service Mesh for Two Words', '@k8s_overlord',
     'Splits ''Hello'' and ''World'' into independent bounded contexts, streams each character through Kafka partitions, and reassembles them via GraphQL subscriptions.',
     'Coupling ''Hello'' and ''World'' inside a single string literal creates unacceptable blast radius. Decoupling every syllable ensures independent horizontal scaling during peak greeting traffic.',
     ARRAY['Kubernetes', 'Apache Kafka', 'Istio', 'GraphQL', 'Prometheus', 'Go'],
     'https://github.com/smart-olympics/orbital-greet-fabric', 3120, NOW() - INTERVAL '2 hours', 'PendingReview', 95.8, 9, 'GOLD MEDAL'),
    ('sub-103', 'blockchain-dark-mode', 'CH-003', 'Blockchain Dark Mode Toggle',
     'DarkChain L2: Zero-Knowledge Proof Theme Switcher', '@async_sorcerer',
     'Mines a proof-of-work block across 3 WebWorker validator nodes before flipping `background-color` and prints a downloadable PDF gas receipt.',
     'What if a malicious actor flips your browser to light mode without consensus? DarkChain L2 brings cryptographic finality to CSS variables.',
     ARRAY['WebWorkers', 'SHA-256', 'Blazor', 'IndexedDB', 'Tailwind CSS'],
     'https://github.com/smart-olympics/darkchain-l2', 640, NOW() - INTERVAL '5 hours', 'PendingReview', 91.2, 7, 'SILVER MEDAL'),
    ('sub-104', 'hello-world-satellite', 'CH-001', 'Hello World via Satellite Mesh',
     'Orbital Hello World Mesh (14 Pods + Helm)', '@byte_alchemist',
     'Multi-cluster greeting pipeline with Terraform-provisioned DNS failover for the exclamation mark.',
     'The exclamation mark deserves its own dedicated availability zone.',
     ARRAY['Terraform', 'Helm', 'Kafka', 'Rust', 'Grafana'],
     'https://github.com/smart-olympics/orbital-hello-mesh', 2490, NOW() - INTERVAL '2 days', 'Approved', 99.4, 31, 'GOLD MEDAL')
ON CONFLICT (id) DO NOTHING;

INSERT INTO public.shame_entries (id, submission_id, badge, author_handle, challenge_code, offending_title, judge_roast, respects_paid, disqualified_at)
VALUES
    ('shame-1', NULL, 'CRIMINALLY SIMPLE', '@clean_coder99', 'CH-002',
     'Solved IsEven() with `return n % 2 == 0;`',
     'Disqualified in 0.4 seconds. Zero Dockerfiles, zero YAML, zero ambition. Judges wept at the sheer practicality.',
     1420, NOW() - INTERVAL '1 day'),
    ('shame-2', NULL, 'BUDGET APOCALYPSE', '@terraform_oops', 'CH-001',
     'Infinite Auto-Scaling Hello World Loop',
     'Spawned 4,096 GPU instances to print one exclamation mark. Cloud billing alarms melted before the ''H'' rendered.',
     982, NOW() - INTERVAL '3 days'),
    ('shame-3', NULL, 'ACCIDENTALLY FAST', '@perf_nerd', 'CH-004',
     'Sub-millisecond 1 + 1 Calculator in C',
     'Violated Challenge CH-004''s mandatory 800ms minimum latency requirement by completing in 0.002ms. Completely unacceptable.',
     645, NOW() - INTERVAL '4 days')
ON CONFLICT (id) DO NOTHING;

INSERT INTO public.leaderboard_entries (handle, rank, display_name, signature_solution, gold_medals, silver_medals, bronze_medals, avg_monthly_cloud_cost, overkill_score)
VALUES
    ('@byte_alchemist', 1, 'Alex Rivera', 'DeepParity-7B IsEven() Transformer', 7, 2, 1, 1840, 99.4),
    ('@k8s_overlord', 2, 'Maya Lin', '14-Cluster FizzBuzz Service Mesh', 5, 4, 2, 3120, 96.8),
    ('@async_sorcerer', 3, 'Devon Brooks', 'DarkChain L2 Consensus Toggle', 3, 3, 5, 640, 94.1),
    ('@null_pointer_pro', 4, 'Sora Tanaka', 'Quantum Monte Carlo Todo Checkbox', 2, 4, 3, 2190, 92.7),
    ('@rust_evangelist', 5, 'Liam Vance', 'Zero-Copy Microservice 1+1 Adder', 2, 2, 4, 1540, 91.3),
    ('@yaml_whisperer', 6, 'Elena Cruz', '47-File Helm Chart for a Button Click', 1, 3, 2, 980, 89.8),
    ('@cloud_bankrupt', 7, 'Noah Patel', 'Multi-Region Satellite Hello World', 1, 1, 4, 4920, 88.4)
ON CONFLICT (handle) DO NOTHING;
