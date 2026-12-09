// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

package com.example.playgaps

import android.os.Bundle
import androidx.appcompat.app.AppCompatActivity
import com.google.android.gms.ads.AdRequest
import com.google.android.gms.ads.AdView
import com.google.android.gms.location.FusedLocationProviderClient
import com.google.firebase.auth.FirebaseAuth

class MainActivity : AppCompatActivity() {
    private val auth = FirebaseAuth.getInstance()
    private val locationClient: FusedLocationProviderClient? = null
    private var adView: AdView? = null

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        auth.createUserWithEmailAndPassword("reader@example.com", "example")
        locationClient?.getLastLocation()
        adView?.loadAd(AdRequest.Builder().build())
        val premiumPlan = "premium subscription"
        check(premiumPlan.isNotEmpty())
    }
}
