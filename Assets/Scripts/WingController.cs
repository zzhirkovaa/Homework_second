using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class WingController : MonoBehaviour
{
    [SerializeField] private Transform _wingCP;

    [Header("Плотность воздуха")]
    [SerializeField] private float _airDensity = 1.225f;

    [Header("Аэродинамические характеристики крыла")]
    [SerializeField] private float _wingArea = 1.5f;
    [SerializeField] private float _wingAspect = 8.0f;

    [SerializeField] private float _wingCDD = 0.02f;
    [SerializeField] private float _wingClaplha = 5.5f;

    private Rigidbody _rigidbody;

    private Vector3 _vPoint;
    private Vector3 _worldVelocity;
    private float _speadMS;
    private float _alphaRad;

    private float _cl, _cd, _qDyn, _lMag, _dMag, _qlidek;
    private bool IsGround;
    private float _startPosition;

    private JetEngine _jetEngine;

    private GUIStyle hdr;
    private GUIStyle val;
    private GUIStyle block;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();

        if (_jetEngine == null)
        {
            _jetEngine = GetComponent<JetEngine>();
        }
    }

    private void FixedUpdate()
    {

        if (IsGround && transform.position.y - 0.5f > _startPosition)
        {

            Debug.Log("Планер взлетел!");
        }

        _vPoint = _rigidbody.GetPointVelocity(_wingCP.position);
        _speadMS = _vPoint.magnitude;

        Vector3 flowDir = (-_vPoint).normalized;
        Vector3 xChord = _wingCP.forward;
        Vector3 zUP = _wingCP.up;
        Vector3 ySpan = _wingCP.right;

        float flowX = Vector3.Dot(flowDir, xChord);
        float flowZ = Vector3.Dot(flowDir, zUP);
        _alphaRad = Mathf.Atan2(flowZ, flowX);

        _cl = _wingClaplha * _alphaRad;
        _cd = _wingCDD + _cl * _cl / (Mathf.PI * _wingAspect * 0.85f);

        _qDyn = 0.5f * _airDensity * _speadMS * _speadMS;
        _lMag = _qDyn * _wingArea * _cl;
        _dMag = _qDyn * _wingArea * _cd;

        Vector3 Ddir = -flowDir;

        Vector3 liftDir = Vector3.Cross(flowDir, ySpan);
        liftDir.Normalize();

        Vector3 L = _lMag * liftDir;
        Vector3 D = _dMag * Ddir;

        _rigidbody.AddForceAtPosition(L + D, _wingCP.position, ForceMode.Force);
    }

    private void StepOne()
    {
        Vector3 xChord = _wingCP.forward;
        Vector3 zUP = _wingCP.up;

        Vector3 flowDir = _speadMS > 0 ? _worldVelocity.normalized : _wingCP.forward;

        float flowX = Vector3.Dot(flowDir, xChord);
        float flowZ = Vector3.Dot(flowDir, zUP);

        _alphaRad = Mathf.Atan2(flowZ, flowX);
    }

    private void OnCollisionEnter(Collision other)
    {
        if (other.gameObject.CompareTag("Ground"))
        {
            _startPosition = transform.position.y;
            IsGround = true;
        }
    }

    private void OnGUI()
    {
        if (hdr == null)
        {
            hdr = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.9f, 0.95f, 1f) }
            };

            val = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleLeft,
                normal = { textColor = new Color(0.85f, 0.85f, 0.95f) }
            };

            block = new GUIStyle(GUI.skin.box);
            block.normal.background = MakeTex(2, 2, new Color(0f, 0f, 0f, 0.55f));
            block.normal.textColor = Color.white;
            block.padding = new RectOffset(8, 8, 4, 4);
        }

        float w = 240;
        float h = 370;
        float x = Screen.width - w - 10;
        float y = 10;

        GUI.color = new Color(0f, 0f, 0f, 0.55f);
        GUI.Box(new Rect(x, y, w, h), "");

        GUI.color = Color.white;

        float pad = 10;
        GUILayout.BeginArea(new Rect(x + pad, y + pad, w - pad * 2, h - pad * 2));

        GUILayout.Label("<b>ПОЛЁТ</b>", hdr);
        GUILayout.Space(4);
        GUILayout.Label($"Скорость     : {_speadMS:F1} м/с   ({_speadMS * 3.6f:F0} км/ч)", val);
        GUILayout.Label($"Высота       : {transform.position.y:F1} м", val);
        GUILayout.Label($"Вертикал. Vz : {_rigidbody.linearVelocity.y:F1} м/с", val);

        GUILayout.Space(10);

        GUILayout.Label("<b>АЭРО</b>", hdr);
        GUILayout.Space(4);
        GUILayout.Label($"Угол атаки    : {_alphaRad * Mathf.Rad2Deg:F1}°", val);
        GUILayout.Label($"Cl (подъём)   : {_cl:F2}", val);
        GUILayout.Label($"Cd (сопр.)    : {_cd:F3}", val);
        GUILayout.Label($"Подъём (L)    : {(int)_lMag} Н", val);
        GUILayout.Label($"Сопротив. (D) : {(int)_dMag} Н", val);
        GUILayout.Label($"Дин. напор q  : {(int)_qDyn} Па", val);

        GUILayout.Space(10);

        if (_jetEngine != null)
        {
            GUILayout.Label("<b>ДВИГАТЕЛЬ</b>", hdr);
            GUILayout.Space(4);
            GUILayout.Label($"Тяга (%)     : {_jetEngine._throttle01 * 100:F0}%", val);
            GUILayout.Label($"Форсаж       : {(_jetEngine._afterBurner ? "ВКЛ" : "ВЫКЛ")}", val);
            GUILayout.Label($"Тяга (Н)     : {(int)_jetEngine._lastAppliedThrust}", val);
        }

        GUILayout.EndArea();

        GUI.color = Color.white;
    }

    private Texture2D MakeTex(int width, int height, Color col)
    {
        Color[] pix = new Color[width * height];
        for (int i = 0; i < pix.Length; i++)
            pix[i] = col;
        Texture2D result = new Texture2D(width, height);
        result.SetPixels(pix);
        result.Apply();
        return result;
    }
}
