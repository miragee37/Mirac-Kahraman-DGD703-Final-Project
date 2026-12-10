// Yerde yürüyen AI için hareket yardımcısı (SUNUCU): sahnede NavMesh varsa NavMeshAgent, yoksa basit yönlendirme
// (engelden kaçınma + zemine yapışma). Engel sorgusu (IsBlocked) ile güvenli bölgeye / denize girmesi engellenir.
using System;
using Fener.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Fener.AI
{
    public class AIMotor : MonoBehaviour
    {
        [Tooltip("Sahnede NavMesh varsa NavMeshAgent kullan")]
        [SerializeField] bool useNavMesh = true;
        [Tooltip("NavMesh arama mesafesi (m)")]
        [SerializeField] float navSampleDistance = 3f;
        [Tooltip("Gövde yarıçapı (m)")]
        [SerializeField] float bodyRadius = 0.4f;
        [Tooltip("Gövde boyu (m)")]
        [SerializeField] float bodyHeight = 2f;
        [Tooltip("Zemin / engel katmanları")]
        [SerializeField] LayerMask groundMask = (1 << Layers.Default) | (1 << Layers.Environment);
        [Tooltip("Tek adımda tırmanılabilecek yükseklik (m)")]
        [SerializeField] float maxStep = 0.6f;
        [Tooltip("Önündeki engeli bu mesafeden (m) fark eder")]
        [SerializeField] float obstacleProbe = 1.3f;
        [Tooltip("Dönüş keskinliği")]
        [SerializeField] float turnSharpness = 8f;
        [Tooltip("Deniz seviyesi: bunun altına (m) inmez")]
        [SerializeField] float minGroundY = 0.25f;

        /// <summary>Bu noktaya girilemez mi? (güvenli bölge vb.) — çağıran AI ayarlar.</summary>
        public Func<Vector3, bool> IsBlocked;
        /// <summary>Yüzü hareket yönüne çevirsin mi? (yengeç yan yürür: false)</summary>
        public bool FaceMovement = true;

        NavMeshAgent m_Agent;
        bool m_UsingNav;
        Vector3 m_LastDest = new Vector3(float.NaN, 0f, 0f);
        Vector3 m_Velocity;
        float m_StuckTimer;
        Vector3 m_LastPos;
        static readonly float[] s_Angles = { 0f, 30f, -30f, 60f, -60f, 95f, -95f, 135f, -135f };

        public bool UsingNavMesh => m_UsingNav;
        public Vector3 Velocity => m_UsingNav && m_Agent != null ? m_Agent.velocity : m_Velocity;
        /// <summary>Son ~1 sn'dir ilerleyemiyor mu?</summary>
        public bool IsStuck => m_StuckTimer > 1.2f;

        /// <summary>SUNUCU: hazırla. server=false ise ajan kapatılır.</summary>
        public void Init(bool server)
        {
            m_Agent = GetComponent<NavMeshAgent>();
            m_LastPos = transform.position;
            if (!server)
            {
                if (m_Agent != null) m_Agent.enabled = false;
                return;
            }
            if (useNavMesh && NavMesh.SamplePosition(transform.position, out var hit, navSampleDistance, NavMesh.AllAreas))
            {
                if (m_Agent == null) m_Agent = gameObject.AddComponent<NavMeshAgent>();
                m_Agent.radius = bodyRadius;
                m_Agent.height = bodyHeight;
                m_Agent.updateRotation = false;
                m_Agent.autoBraking = true;
                m_Agent.acceleration = 20f;
                m_Agent.angularSpeed = 360f;
                m_Agent.enabled = true;
                m_Agent.Warp(hit.position);
                m_UsingNav = m_Agent.isOnNavMesh;
            }
            else
            {
                if (m_Agent != null) m_Agent.enabled = false;
                m_UsingNav = false;
                SnapToGround();
            }
        }

        /// <summary>SUNUCU: hedefe doğru ilerle. true = vardı (stopDistance içinde).</summary>
        public bool MoveTo(Vector3 target, float speed, float dt, float stopDistance = 0.3f)
        {
            Vector3 flat = target - transform.position; flat.y = 0f;
            float dist = flat.magnitude;
            UpdateStuck(dt, speed);
            if (dist <= stopDistance) { Stop(); return true; }

            if (m_UsingNav && m_Agent != null && m_Agent.isOnNavMesh)
            {
                m_Agent.speed = speed;
                m_Agent.stoppingDistance = stopDistance;
                if (float.IsNaN(m_LastDest.x) || (m_LastDest - target).sqrMagnitude > 0.5f)
                {
                    m_LastDest = target;
                    m_Agent.SetDestination(target);
                }
                Vector3 next = transform.position + m_Agent.desiredVelocity * dt * 3f;
                bool blocked = IsBlocked != null && IsBlocked(next);
                m_Agent.isStopped = blocked;
                if (FaceMovement && m_Agent.velocity.sqrMagnitude > 0.05f) Face(m_Agent.velocity, dt);
                return false;
            }
            return SteerStep(flat / Mathf.Max(0.001f, dist), Mathf.Min(speed * dt, dist), speed, dt);
        }

        /// <summary>SUNUCU: verilen yöne bir adım (kaçma, yan yürüme).</summary>
        public void MoveDirection(Vector3 dir, float speed, float dt)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) { Stop(); return; }
            dir.Normalize();
            UpdateStuck(dt, speed);
            if (m_UsingNav && m_Agent != null && m_Agent.isOnNavMesh)
            {
                Vector3 p = transform.position + dir * Mathf.Max(1.5f, speed);
                if (NavMesh.SamplePosition(p, out var hit, 2f, NavMesh.AllAreas) && (IsBlocked == null || !IsBlocked(hit.position)))
                {
                    m_Agent.isStopped = false;
                    m_Agent.speed = speed;
                    m_Agent.SetDestination(hit.position);
                    m_LastDest = hit.position;
                }
                else m_Agent.isStopped = true;
                if (FaceMovement && m_Agent.velocity.sqrMagnitude > 0.05f) Face(m_Agent.velocity, dt);
                return;
            }
            SteerStep(dir, speed * dt, speed, dt);
        }

        bool SteerStep(Vector3 dir, float step, float speed, float dt)
        {
            Vector3 pos = transform.position;
            Vector3 chosen = Vector3.zero; Vector3 chosenGround = pos;
            for (int i = 0; i < s_Angles.Length; i++)
            {
                Vector3 cand = Quaternion.Euler(0f, s_Angles[i], 0f) * dir;
                if (CanStep(pos, cand, step, out Vector3 g)) { chosen = cand; chosenGround = g; break; }
            }
            if (chosen == Vector3.zero) { m_Velocity = Vector3.zero; return false; }
            Vector3 np = chosenGround;
            transform.position = np;
            m_Velocity = (np - pos) / Mathf.Max(0.0001f, dt);
            if (FaceMovement) Face(chosen, dt);
            return false;
        }

        bool CanStep(Vector3 pos, Vector3 dir, float step, out Vector3 ground)
        {
            ground = pos;
            Vector3 chest = pos + Vector3.up * Mathf.Min(1f, bodyHeight * 0.5f);
            if (Physics.SphereCast(chest, bodyRadius * 0.8f, dir, out var block, obstacleProbe, groundMask, QueryTriggerInteraction.Ignore)
                && Vector3.Angle(block.normal, Vector3.up) > 50f && !block.collider.transform.IsChildOf(transform)) return false;
            Vector3 next = pos + dir * step;
            if (!GroundAt(next, pos.y, out float gy)) return false;
            if (gy - pos.y > maxStep) return false;
            if (gy < minGroundY) return false;
            ground = new Vector3(next.x, gy, next.z);
            // Önümüzde uçurum/deniz var mı (ileriye bakış)
            Vector3 ahead = pos + dir * (obstacleProbe + 0.5f);
            if (GroundAt(ahead, pos.y, out float ay) && ay < minGroundY) return false;
            if (IsBlocked != null && (IsBlocked(ground) || IsBlocked(pos + dir * (bodyRadius + 0.6f)))) return false;
            return true;
        }

        bool GroundAt(Vector3 p, float refY, out float y)
        {
            Vector3 o = new Vector3(p.x, refY + maxStep + 1.2f, p.z);
            if (Physics.Raycast(o, Vector3.down, out var hit, maxStep + 6f, groundMask, QueryTriggerInteraction.Ignore))
            {
                y = hit.point.y;
                return true;
            }
            y = refY;
            return false;
        }

        public void SnapToGround()
        {
            if (GroundAt(transform.position, transform.position.y, out float y)) transform.position = new Vector3(transform.position.x, y, transform.position.z);
        }

        public void Stop()
        {
            m_Velocity = Vector3.zero;
            if (m_UsingNav && m_Agent != null && m_Agent.isOnNavMesh) { m_Agent.isStopped = true; m_Agent.velocity = Vector3.zero; }
        }

        /// <summary>SUNUCU: anında ışınla.</summary>
        public void Warp(Vector3 p)
        {
            m_LastDest = new Vector3(float.NaN, 0f, 0f);
            if (m_UsingNav && m_Agent != null && m_Agent.enabled)
            {
                if (NavMesh.SamplePosition(p, out var hit, navSampleDistance, NavMesh.AllAreas)) { m_Agent.Warp(hit.position); return; }
            }
            transform.position = p;
            SnapToGround();
            m_LastPos = transform.position;
        }

        public void Face(Vector3 dir, float dt)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized), 1f - Mathf.Exp(-turnSharpness * dt));
        }

        void UpdateStuck(float dt, float speed)
        {
            float moved = (transform.position - m_LastPos).magnitude;
            m_LastPos = transform.position;
            if (speed > 0.1f && moved < speed * dt * 0.15f) m_StuckTimer += dt; else m_StuckTimer = 0f;
        }
    }
}
